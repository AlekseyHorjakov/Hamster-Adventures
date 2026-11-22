using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Нарезка 16 листов трёхфазной гиены-босса на кадры + импорт-настройки кадров.
///
/// Идемпотентен: PNG перезаписывается только если байты изменились, импорт-настройки
/// применяются всегда (повторный запуск не плодит файлы и не ломает ссылки).
///
/// Раскладка определяется по СОДЕРЖИМОМУ (полосы строк с непрозрачными пикселями), а не по
/// аспекту листа: в исходниках Phase_2_Attack (2172x724) и Phase_2_Hit (2172x337) картинки
/// лежат в одну полосу 12x1, хотя аспект намекает на сетку 4x3.
///
/// Кадр обрезается по альфе, затем все кадры одного действия приводятся к общему холсту:
/// низ по одной линии, ступни (центр масс нижних 8% пикселей) по центру — иначе анимация
/// «плывёт» вбок на позах с вытянутыми лапами/дугой удара.
///
/// Меню: Tools -> Хомяк -> Босс: нарезать фазы
/// Batch: -executeMethod HyenaBossPhasesImporter.Run
/// </summary>
public static class HyenaBossPhasesImporter
{
    private const string SourceDir = "Assets/Art/Enemies/HyenaBoss/Source";
    private const string PhasesDir = "Assets/Art/Enemies/HyenaBoss/Phases";

    private const int FramesPerSheet = 12;
    private const float BossHeightUnits = 3.0f;   // рост босса фазы 1 в мировых юнитах
    private const int AlphaThreshold = 8;         // alpha/255 > ~0.03
    private const int MinRowBandHeight = 40;      // 1-2 px мусорные полосы не считаем рядом
    private const int MaxTextureSize = 2048;

    private sealed class Job
    {
        public string File;   // Hyena_Phase_1_Idle.png
        public int Phase;
        public string Action;
    }

    private static readonly Job[] Jobs =
    {
        new Job { File = "Hyena_Phase_1_Idle.png",  Phase = 1, Action = "Idle" },
        new Job { File = "Hyena_Phase_1_Run.png",   Phase = 1, Action = "Run" },
        new Job { File = "Hyena_Phase_1_Attack.png",Phase = 1, Action = "Attack" },
        new Job { File = "Hyena_Phase_1_Hit.png",   Phase = 1, Action = "Hit" },
        new Job { File = "Hyena_Phase_1_Jump.png",  Phase = 1, Action = "Jump" },
        new Job { File = "Hyena_Phase_2_Idle.png",  Phase = 2, Action = "Idle" },
        new Job { File = "Hyena_Phase_2_Run.png",   Phase = 2, Action = "Run" },
        new Job { File = "Hyena_Phase_2_Attack.png",Phase = 2, Action = "Attack" },
        new Job { File = "Hyena_Phase_2_Hit.png",   Phase = 2, Action = "Hit" },
        new Job { File = "Hyena_Phase_2_Jump.png",  Phase = 2, Action = "Jump" },
        new Job { File = "Hyena_Phase_3_Idle.png",  Phase = 3, Action = "Idle" },
        new Job { File = "Hyena_Phase_3_Run.png",   Phase = 3, Action = "Run" },
        new Job { File = "Hyena_Phase_3_Attack.png",Phase = 3, Action = "Attack" },
        new Job { File = "Hyena_Phase_3_Hit.png",   Phase = 3, Action = "Hit" },
        new Job { File = "Hyena_Phase_3_Jump.png",  Phase = 3, Action = "Jump" },
        new Job { File = "Hyena_Phase_3_Super_Attack.png", Phase = 3, Action = "SuperAttack" },
    };

    private sealed class Frame
    {
        public Color32[] Pixels;   // bottom-up, как в Unity
        public int Width;
        public int Height;
        public bool Empty;
    }

    private sealed class OutputFile
    {
        public string Path;
        public int HeightPx;
    }

    [MenuItem("Tools/Хомяк/Босс: нарезать фазы")]
    public static void RunFromMenu()
    {
        Run();
    }

    public static void Run()
    {
        var log = new System.Text.StringBuilder();
        var outputs = new List<OutputFile>();
        List<Frame> deathSource = null;
        int written = 0, skipped = 0, failures = 0;

        log.AppendLine("[BossSlices] старт: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        log.AppendLine("[BossSlices] исходники: " + SourceDir);

        foreach (Job job in Jobs)
        {
            string abs = Path.GetFullPath(Path.Combine(Application.dataPath, "../", SourceDir, job.File));
            if (!File.Exists(abs))
            {
                Debug.LogError("[BossSlices] нет листа: " + abs);
                log.AppendLine("ОШИБКА нет листа: " + job.File);
                failures++;
                continue;
            }

            int w, h;
            Color32[] sheet = LoadPixels(abs, out w, out h);
            if (sheet == null)
            {
                log.AppendLine("ОШИБКА декод: " + job.File);
                failures++;
                continue;
            }

            List<Frame> frames = Slice(sheet, w, h, job, log);
            if (frames == null || frames.Count != FramesPerSheet)
            {
                log.AppendLine("ОШИБКА нарезки: " + job.File + " (кадров " + (frames == null ? 0 : frames.Count) + ")");
                failures++;
                continue;
            }

            string dstDir = Path.Combine(PhasesDir, "Phase" + job.Phase, job.Action).Replace('\\', '/');
            Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "../", dstDir)));

            for (int i = 0; i < frames.Count; i++)
            {
                string rel = dstDir + "/Boss_P" + job.Phase + "_" + job.Action + "_" + (i + 1).ToString("00") + ".png";
                string absOut = Path.GetFullPath(Path.Combine(Application.dataPath, "../", rel));
                byte[] png = Encode(frames[i]);
                if (png == null)
                {
                    log.AppendLine("ОШИБКА энкода: " + rel);
                    failures++;
                    continue;
                }

                if (File.Exists(absOut) && SameBytes(File.ReadAllBytes(absOut), png))
                {
                    skipped++;
                }
                else
                {
                    File.WriteAllBytes(absOut, png);
                    written++;
                }
                outputs.Add(new OutputFile { Path = rel, HeightPx = frames[i].Height });
            }

            if (job.Phase == 3 && job.Action == "Hit")
                deathSource = frames;
        }

        // Death: отдельного листа нет — берём последние 6 кадров Phase3 Hit (честно фиксируем в логе).
        if (deathSource != null)
        {
            string dstDir = PhasesDir + "/Phase3/Death";
            Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "../", dstDir)));
            int from = Mathf.Max(0, deathSource.Count - 6);
            for (int i = from; i < deathSource.Count; i++)
            {
                string rel = dstDir + "/Boss_P3_Death_" + (i - from + 1).ToString("00") + ".png";
                string absOut = Path.GetFullPath(Path.Combine(Application.dataPath, "../", rel));
                byte[] png = Encode(deathSource[i]);
                if (png == null) { failures++; continue; }
                if (File.Exists(absOut) && SameBytes(File.ReadAllBytes(absOut), png)) skipped++;
                else { File.WriteAllBytes(absOut, png); written++; }
                outputs.Add(new OutputFile { Path = rel, HeightPx = deathSource[i].Height });
            }
            log.AppendLine("Death: 6 кадров из последних 6 кадров Hyena_Phase_3_Hit (отдельного листа нет)");
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // PPU один для всех фаз: считаем по высоте кадра Phase1/Idle, чтобы рост босса фазы 1 был 3.0.
        int refHeight = 0;
        foreach (OutputFile o in outputs)
            if (o.Path.Contains("/Phase1/Idle/") && o.HeightPx > refHeight) refHeight = o.HeightPx;
        if (refHeight <= 0) refHeight = 256;

        float ppu = Mathf.Round(refHeight / BossHeightUnits * 10f) / 10f;
        log.AppendLine("PPU = " + ppu.ToString("0.0") + " (кадр Phase1/Idle " + refHeight + " px -> "
                       + (refHeight / ppu).ToString("0.00") + " юнита)");

        foreach (OutputFile o in outputs)
            ApplyImportSettings(o.Path, ppu);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        log.AppendLine("итого: файлов " + outputs.Count + ", записано " + written + ", без изменений "
                       + skipped + ", ошибок " + failures);
        Debug.Log(log.ToString());

        if (failures > 0)
            EditorApplication.Exit(1);
    }

    // ---------- декодирование / кодирование (без импортёра: исходники не трогаем) ----------

    private static Color32[] LoadPixels(string absolutePath, out int width, out int height)
    {
        width = height = 0;
        byte[] bytes = File.ReadAllBytes(absolutePath);
        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!ImageConversion.LoadImage(tex, bytes, false))
            {
                Debug.LogError("[BossSlices] не удалось декодировать PNG: " + absolutePath);
                return null;
            }
            width = tex.width;
            height = tex.height;
            Color32[] px = tex.GetPixels32();
            return px;
        }
        catch (Exception e)
        {
            Debug.LogError("[BossSlices] исключение при декоде " + absolutePath + ": " + e);
            return null;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }

    private static byte[] Encode(Frame f)
    {
        Texture2D tex = new Texture2D(f.Width, f.Height, TextureFormat.RGBA32, false);
        try
        {
            tex.SetPixels32(f.Pixels);
            tex.Apply(false, false);
            return ImageConversion.EncodeToPNG(tex);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }

    private static bool SameBytes(byte[] a, byte[] b)
    {
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++)
            if (a[i] != b[i]) return false;
        return true;
    }

    // ---------- нарезка ----------

    private static List<Frame> Slice(Color32[] sheet, int w, int h, Job job, System.Text.StringBuilder log)
    {
        // 1. полосы строк с контентом (bottom-up индексация пиксельного массива)
        List<int[]> bands = RowBands(sheet, w, h);
        List<int[]> tall = new List<int[]>();
        foreach (int[] b in bands)
            if (b[1] - b[0] >= MinRowBandHeight) tall.Add(b);

        int rows = tall.Count;
        if (rows < 1 || FramesPerSheet % rows != 0)
        {
            log.AppendLine("ВНИМАНИЕ " + job.File + ": полос " + bands.Count + " (годных " + rows
                           + "), падаю на 12x1");
            tall.Clear();
            tall.Add(new[] { 0, h });
            rows = 1;
        }
        int cols = FramesPerSheet / rows;
        int cellW = Mathf.Max(1, w / cols);

        log.AppendLine(job.File + ": " + w + "x" + h + " -> " + rows + "x" + cols
                       + " (cell " + cellW + "x" + (h / rows) + ", полос " + bands.Count + ")");

        // 2. по кадрам: bbox по альфе + центр масс «ступней»
        var bboxes = new int[FramesPerSheet][];      // xmin, xmax, ymin, ymax (bottom-up)
        var feetX = new float[FramesPerSheet];
        var empty = new bool[FramesPerSheet];
        int maxLeft = 0, maxRight = 0, maxH = 1;

        for (int r = 0; r < rows; r++)
        {
            int[] band = tall[rows - 1 - r];         // 0-й ряд кадра = верхняя полоса
            int by0 = band[0], by1 = band[1];
            for (int c = 0; c < cols; c++)
            {
                int idx = r * cols + c;
                int x0 = c * cellW;
                int x1 = (c == cols - 1) ? w : (c + 1) * cellW;

                int xmin = int.MaxValue, xmax = -1, ymin = int.MaxValue, ymax = -1;
                for (int y = by0; y < by1; y++)
                {
                    int rowOff = y * w;
                    for (int x = x0; x < x1; x++)
                    {
                        if (sheet[rowOff + x].a <= AlphaThreshold) continue;
                        if (x < xmin) xmin = x;
                        if (x > xmax) xmax = x;
                        if (y < ymin) ymin = y;
                        if (y > ymax) ymax = y;
                    }
                }

                if (xmax < 0)
                {
                    empty[idx] = true;
                    bboxes[idx] = new[] { 0, 0, 0, 0 };
                    log.AppendLine("ВНИМАНИЕ " + job.File + ": кадр " + (idx + 1) + " пустой");
                    continue;
                }

                bboxes[idx] = new[] { xmin, xmax, ymin, ymax };

                int feetHeight = Mathf.Max(3, Mathf.RoundToInt((ymax - ymin + 1) * 0.08f));
                float sum = 0f, weight = 0f;
                for (int y = ymin; y <= Mathf.Min(ymax, ymin + feetHeight); y++)
                {
                    int rowOff = y * w;
                    for (int x = xmin; x <= xmax; x++)
                    {
                        byte a = sheet[rowOff + x].a;
                        if (a <= AlphaThreshold) continue;
                        sum += x * a;
                        weight += a;
                    }
                }
                feetX[idx] = weight > 0f ? sum / weight : (xmin + xmax) * 0.5f;

                int leftExtent = Mathf.CeilToInt(feetX[idx] - xmin) + 1;
                int rightExtent = Mathf.CeilToInt(xmax - feetX[idx]) + 1;
                if (leftExtent > maxLeft) maxLeft = leftExtent;
                if (rightExtent > maxRight) maxRight = rightExtent;
                int height = ymax - ymin + 1;
                if (height > maxH) maxH = height;

                if (xmin <= x0 + 1 || xmax >= x1 - 2)
                    log.AppendLine("ВНИМАНИЕ " + job.File + ": кадр " + (idx + 1)
                                   + " упирается в границу ячейки (возможен обрез/подхват соседа)");
            }
        }

        int canvasW = maxLeft + maxRight;
        int canvasH = maxH;

        // 3. сборка кадров на общий холст: низ по линии, ступни по центру
        var frames = new List<Frame>(FramesPerSheet);
        for (int i = 0; i < FramesPerSheet; i++)
        {
            var f = new Frame { Width = canvasW, Height = canvasH, Pixels = new Color32[canvasW * canvasH] };
            frames.Add(f);
            if (empty[i]) continue;

            int[] bb = bboxes[i];
            int leftExtent = Mathf.CeilToInt(feetX[i] - bb[0]) + 1;
            int destX = maxLeft - leftExtent;

            for (int y = bb[2]; y <= bb[3]; y++)
            {
                int srcOff = y * w;
                int dstOff = (y - bb[2]) * canvasW + destX;
                for (int x = bb[0]; x <= bb[1]; x++)
                    f.Pixels[dstOff + (x - bb[0])] = sheet[srcOff + x];
            }
        }

        log.AppendLine("    холст " + canvasW + "x" + canvasH + ", кадров " + FramesPerSheet);
        return frames;
    }

    private static List<int[]> RowBands(Color32[] sheet, int w, int h)
    {
        var bands = new List<int[]>();
        int start = -1;
        for (int y = 0; y < h; y++)
        {
            bool any = false;
            int off = y * w;
            for (int x = 0; x < w; x++)
            {
                if (sheet[off + x].a > AlphaThreshold) { any = true; break; }
            }
            if (any && start < 0) start = y;
            else if (!any && start >= 0) { bands.Add(new[] { start, y }); start = -1; }
        }
        if (start >= 0) bands.Add(new[] { start, h });
        return bands;
    }

    // ---------- импорт ----------

    private static void ApplyImportSettings(string path, float ppu)
    {
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null)
            {
                Debug.LogError("[BossSlices] нет TextureImporter для " + path);
                return;
            }
        }

        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = ppu;
        ti.filterMode = FilterMode.Bilinear;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.maxTextureSize = MaxTextureSize;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.sRGBTexture = true;
        ti.textureShape = TextureImporterShape.Texture2D;
        ti.isReadable = false;

        TextureImporterSettings settings = new TextureImporterSettings();
        ti.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
        settings.spritePivot = new Vector2(0.5f, 0f);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteGenerateFallbackPhysicsShape = false;
        ti.SetTextureSettings(settings);

        ti.SaveAndReimport();
    }
}
