using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Пересборка кадров щуки (PikeLeap): лист Pike_JumpSheet.png 2172x724 -> 6x2 = 12 кадров.
///
/// Что делает иначе, чем прежняя нарезка:
///  - кадры обрезаются по альфе и приводятся к общему холсту (низ контента на нижней линии,
///    крепление по центру масс «воды» — нижние 8% высоты), поэтому спрайт не «прыгает» вбок
///    и вода остаётся на месте, а рыба идёт по дуге как нарисовано;
///  - пивот bottom-center (alignment 7 + pivot 0.5/0) — объект позиционируется по линии воды;
///  - compression = None, Bilinear, maxTextureSize 2048, mipmaps off, PPU 100 (как в проекте);
///  - идемпотентно: PNG перезаписывается только при изменении байтов, GUID/мета не меняются,
///    поэтому ссылки в сцене (PikeLeap.frames) не рвутся.
///
/// Меню: Tools -> Хомяк -> Щука: пересобрать слайсы
/// Batch: -executeMethod PikeResliceBuilder.Run
/// </summary>
public static class PikeResliceBuilder
{
    private const string SourcePath = "Assets/Art/Enemies/Pike/Source/Pike_JumpSheet.png";
    private const string OutDir = "Assets/Art/Enemies/Pike/Slices";
    private const int Cols = 6;
    private const int Rows = 2;
    private const int FrameCount = Cols * Rows;
    private const float PixelsPerUnit = 100f;
    private const int AlphaThreshold = 8;
    private const int MaxTextureSize = 2048;

    [MenuItem("Tools/Хомяк/Щука: пересобрать слайсы")]
    public static void RunFromMenu()
    {
        Run();
    }

    public static void Run()
    {
        string srcAbs = Path.GetFullPath(Path.Combine(Application.dataPath, "../", SourcePath));
        if (!File.Exists(srcAbs))
        {
            Debug.LogError("[PikeSlices] нет листа: " + srcAbs);
            EditorApplication.Exit(1);
            return;
        }

        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        Color32[] sheet;
        int w, h;
        try
        {
            if (!ImageConversion.LoadImage(tex, File.ReadAllBytes(srcAbs), false))
            {
                Debug.LogError("[PikeSlices] не удалось декодировать " + SourcePath);
                EditorApplication.Exit(1);
                return;
            }
            w = tex.width;
            h = tex.height;
            sheet = tex.GetPixels32();
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(tex);
        }

        int cellW = w / Cols;
        int cellH = h / Rows;
        Debug.Log($"[PikeSlices] лист {w}x{h}, сетка {Rows}x{Cols}, кадр {cellW}x{cellH}");

        // 1. bbox по альфе + центр масс нижней полосы (линия воды) для каждого кадра
        var boxes = new int[FrameCount][];
        var anchorX = new float[FrameCount];
        var empty = new bool[FrameCount];
        int maxLeft = 0, maxRight = 0, maxH = 1;

        for (int r = 0; r < Rows; r++)
        {
            for (int c = 0; c < Cols; c++)
            {
                int idx = r * Cols + c;
                int x0 = c * cellW;
                int x1 = (c == Cols - 1) ? w : (c + 1) * cellW;
                // r = 0 — верхняя полоса листа; в пиксельном массиве Unity y считается снизу
                int y0 = (Rows - 1 - r) * cellH;
                int y1 = (Rows - r) * cellH;

                int xmin = int.MaxValue, xmax = -1, ymin = int.MaxValue, ymax = -1;
                for (int y = y0; y < y1; y++)
                {
                    int off = y * w;
                    for (int x = x0; x < x1; x++)
                    {
                        if (sheet[off + x].a <= AlphaThreshold) continue;
                        if (x < xmin) xmin = x;
                        if (x > xmax) xmax = x;
                        if (y < ymin) ymin = y;
                        if (y > ymax) ymax = y;
                    }
                }

                if (xmax < 0)
                {
                    empty[idx] = true;
                    boxes[idx] = new[] { 0, 0, 0, 0 };
                    Debug.LogWarning($"[PikeSlices] кадр {idx + 1} пустой");
                    continue;
                }

                boxes[idx] = new[] { xmin, xmax, ymin, ymax };

                int band = Mathf.Max(3, Mathf.RoundToInt((ymax - ymin + 1) * 0.08f));
                float sum = 0f, weight = 0f;
                for (int y = ymin; y <= Mathf.Min(ymax, ymin + band); y++)
                {
                    int off = y * w;
                    for (int x = xmin; x <= xmax; x++)
                    {
                        byte a = sheet[off + x].a;
                        if (a <= AlphaThreshold) continue;
                        sum += x * a;
                        weight += a;
                    }
                }
                anchorX[idx] = weight > 0f ? sum / weight : (xmin + xmax) * 0.5f;

                int left = Mathf.CeilToInt(anchorX[idx] - xmin) + 1;
                int right = Mathf.CeilToInt(xmax - anchorX[idx]) + 1;
                if (left > maxLeft) maxLeft = left;
                if (right > maxRight) maxRight = right;
                int height = ymax - ymin + 1;
                if (height > maxH) maxH = height;
            }
        }

        int canvasW = maxLeft + maxRight;
        int canvasH = maxH;
        Debug.Log($"[PikeSlices] общий холст {canvasW}x{canvasH}, PPU {PixelsPerUnit}");

        // 2. сборка кадров на общий холст
        Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "../", OutDir)));
        int written = 0, skipped = 0;
        var paths = new List<string>(FrameCount);

        for (int i = 0; i < FrameCount; i++)
        {
            Color32[] canvas = new Color32[canvasW * canvasH];
            if (!empty[i])
            {
                int[] bb = boxes[i];
                int left = Mathf.CeilToInt(anchorX[i] - bb[0]) + 1;
                int destX = maxLeft - left;
                for (int y = bb[2]; y <= bb[3]; y++)
                {
                    int srcOff = y * w;
                    int dstOff = (y - bb[2]) * canvasW + destX;
                    for (int x = bb[0]; x <= bb[1]; x++)
                        canvas[dstOff + (x - bb[0])] = sheet[srcOff + x];
                }
            }

            Texture2D frame = new Texture2D(canvasW, canvasH, TextureFormat.RGBA32, false);
            byte[] png;
            try
            {
                frame.SetPixels32(canvas);
                frame.Apply(false, false);
                png = ImageConversion.EncodeToPNG(frame);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(frame);
            }

            string rel = $"{OutDir}/Pike_Jump_{i + 1:00}.png";
            string abs = Path.GetFullPath(Path.Combine(Application.dataPath, "../", rel));
            if (File.Exists(abs))
            {
                byte[] old = File.ReadAllBytes(abs);
                bool same = old.Length == png.Length;
                if (same)
                    for (int k = 0; k < old.Length; k++)
                        if (old[k] != png[k]) { same = false; break; }
                if (same) { skipped++; paths.Add(rel); continue; }
            }
            File.WriteAllBytes(abs, png);
            written++;
            paths.Add(rel);
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // 3. импорт-настройки: единый PPU по листу, пивот снизу, без компрессии
        foreach (string rel in paths)
        {
            TextureImporter ti = AssetImporter.GetAtPath(rel) as TextureImporter;
            if (ti == null)
            {
                AssetDatabase.ImportAsset(rel, ImportAssetOptions.ForceSynchronousImport);
                ti = AssetImporter.GetAtPath(rel) as TextureImporter;
                if (ti == null) { Debug.LogError("[PikeSlices] нет TextureImporter: " + rel); continue; }
            }

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = PixelsPerUnit;
            ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.maxTextureSize = MaxTextureSize;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.sRGBTexture = true;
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

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // 4. итог для отчёта: высота кадра в юнитах при текущем PPU
        Debug.Log($"[PikeSlices] кадров {paths.Count}: записано {written}, без изменений {skipped}. " +
                  $"Холст {canvasW}x{canvasH} px = {canvasW / PixelsPerUnit:0.00}x{canvasH / PixelsPerUnit:0.00} юнита при PPU {PixelsPerUnit}.");
    }
}
