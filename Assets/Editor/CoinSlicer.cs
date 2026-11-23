using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Нарезка листа монет Reward_Coin.png (1254x1254) на кадры вращения.
/// На листе 8 крупных монет (2 ряда по 4) + 3 средних и мелкие искры — берём только крупные.
/// Импорт: PPU такой, чтобы высота монеты была 0.5 юнита, пивот center, без компрессии.
///
/// Меню: Tools -> Хомяк -> Монеты: нарезать лист
/// Batch: -executeMethod CoinSlicer.Run
/// </summary>
public static class CoinSlicer
{
    private const string SourcePath = "Assets/Art/Level01/ModularSources/Interactables/Reward_Coin.png";
    private const string OutDir = "Assets/Art/Level01/Coins";
    private const float TargetHeightUnits = 0.5f;
    private const int MinComponentArea = 10000;
    private const int AlphaThreshold = 8;
    private const int ExpectedFrames = 8;

    [MenuItem("Tools/Хомяк/Монеты: нарезать лист")]
    public static void RunFromMenu() => Run();

    public static void Run()
    {
        string srcAbs = Path.GetFullPath(Path.Combine(Application.dataPath, "../", SourcePath));
        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        Color32[] px;
        int w, h;
        try
        {
            if (!ImageConversion.LoadImage(tex, File.ReadAllBytes(srcAbs), false))
            {
                Debug.LogError("[Coins] не удалось декодировать " + SourcePath);
                EditorApplication.Exit(1);
                return;
            }
            w = tex.width; h = tex.height; px = tex.GetPixels32();
        }
        finally { UnityEngine.Object.DestroyImmediate(tex); }

        // связные компоненты (8-связность), только крупные
        bool[] seen = new bool[px.Length];
        var boxes = new List<int[]>(); // x0,y0,x1,y1 (bottom-up)
        var stack = new Stack<int>();
        for (int i = 0; i < px.Length; i++)
        {
            if (seen[i] || px[i].a <= AlphaThreshold) continue;
            int x0 = i % w, y0 = i / w, x1 = x0, y1 = y0, area = 0;
            seen[i] = true; stack.Push(i);
            while (stack.Count > 0)
            {
                int c = stack.Pop(); area++;
                int cx = c % w, cy = c / w;
                if (cx < x0) x0 = cx; if (cx > x1) x1 = cx;
                if (cy < y0) y0 = cy; if (cy > y1) y1 = cy;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = cx + dx, ny = cy + dy;
                        if (nx < 0 || nx >= w || ny < 0 || ny >= h) continue;
                        int ni = ny * w + nx;
                        if (seen[ni] || px[ni].a <= AlphaThreshold) continue;
                        seen[ni] = true; stack.Push(ni);
                    }
            }
            if (area >= MinComponentArea) boxes.Add(new[] { x0, y0, x1, y1 });
        }

        // сверху-вниз, слева-направо (индексы bottom-up -> сортируем по y1 убыв.)
        boxes.Sort((a, b) =>
        {
            int ra = (h - 1 - a[3]) / 400, rb = (h - 1 - b[3]) / 400;
            if (ra != rb) return ra.CompareTo(rb);
            return a[0].CompareTo(b[0]);
        });

        Debug.Log("[Coins] лист " + w + "x" + h + ", крупных компонент: " + boxes.Count);
        if (boxes.Count < ExpectedFrames)
        {
            Debug.LogError("[Coins] ожидалось " + ExpectedFrames + " кадров, найдено " + boxes.Count);
            EditorApplication.Exit(1);
            return;
        }

        int cw = 0, ch = 0;
        for (int i = 0; i < ExpectedFrames; i++)
        {
            cw = Mathf.Max(cw, boxes[i][2] - boxes[i][0] + 1);
            ch = Mathf.Max(ch, boxes[i][3] - boxes[i][1] + 1);
        }

        Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "../", OutDir)));
        var paths = new List<string>();
        int written = 0, skipped = 0;

        for (int i = 0; i < ExpectedFrames; i++)
        {
            int[] bb = boxes[i];
            int fw = bb[2] - bb[0] + 1, fh = bb[3] - bb[1] + 1;
            Color32[] canvas = new Color32[cw * ch];
            int offX = (cw - fw) / 2, offY = (ch - fh) / 2;
            for (int y = 0; y < fh; y++)
            {
                int srcOff = (bb[1] + y) * w + bb[0];
                int dstOff = (offY + y) * cw + offX;
                for (int x = 0; x < fw; x++) canvas[dstOff + x] = px[srcOff + x];
            }

            Texture2D frame = new Texture2D(cw, ch, TextureFormat.RGBA32, false);
            byte[] png;
            try
            {
                frame.SetPixels32(canvas); frame.Apply(false, false);
                png = ImageConversion.EncodeToPNG(frame);
            }
            finally { UnityEngine.Object.DestroyImmediate(frame); }

            string rel = OutDir + "/Coin_" + (i + 1).ToString("00") + ".png";
            string abs = Path.GetFullPath(Path.Combine(Application.dataPath, "../", rel));
            if (File.Exists(abs))
            {
                byte[] old = File.ReadAllBytes(abs);
                bool same = old.Length == png.Length;
                if (same) for (int k = 0; k < old.Length; k++) if (old[k] != png[k]) { same = false; break; }
                if (same) { skipped++; paths.Add(rel); continue; }
            }
            File.WriteAllBytes(abs, png);
            written++;
            paths.Add(rel);
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        float ppu = Mathf.Round(ch / TargetHeightUnits * 10f) / 10f;
        foreach (string rel in paths)
        {
            TextureImporter ti = AssetImporter.GetAtPath(rel) as TextureImporter;
            if (ti == null)
            {
                AssetDatabase.ImportAsset(rel, ImportAssetOptions.ForceSynchronousImport);
                ti = AssetImporter.GetAtPath(rel) as TextureImporter;
                if (ti == null) continue;
            }
            // Сначала читаем настройки, правим их и применяем, и только ПОТОМ выставляем
            // остальные свойства импортёра: SetTextureSettings перезаписывает часть полей,
            // из-за чего PPU/компрессия иначе откатываются к дефолту.
            TextureImporterSettings s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteAlignment = (int)SpriteAlignment.Center;
            s.spritePivot = new Vector2(0.5f, 0.5f);
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteGenerateFallbackPhysicsShape = false;
            s.spritePixelsPerUnit = ppu;
            ti.SetTextureSettings(s);

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = ppu;
            ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.maxTextureSize = 1024;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.sRGBTexture = true;
            ti.isReadable = false;
            ti.SaveAndReimport();
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Debug.Log("[Coins] кадров " + paths.Count + " (записано " + written + ", без изменений " + skipped +
                  "), холст " + cw + "x" + ch + ", PPU " + ppu.ToString("0.0") +
                  " -> высота " + (ch / ppu).ToString("0.00") + " юнита");
    }
}
