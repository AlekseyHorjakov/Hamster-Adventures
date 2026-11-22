using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Собирает префабы каменных плит для зоны II и тестовую сцену со снимком.
///
/// Замеры спрайтов (PPU 100):
///   Stone_10      (WaterSlices) 270x166 px = 2.70x1.66 юнита, плоский верх с 30 px (18.1% от верха)
///   Cliff_Small_A (ModularSlices) 185x218 px = 1.85x2.18 юнита, плоский верх с 2 px (0.9%)
///
/// Правило префаба: КОРЕНЬ = линия, на которую встаёт игрок (верх коллайдера).
/// Визуал опускается так, чтобы плоская поверхность камня совпала с корнем.
///
/// Меню: Tools -> Хомяк -> Зона II: префабы плит над водой (и снимок)
/// Batch/GUI: -executeMethod WaterPlatformBuilder.Build
/// </summary>
public static class WaterPlatformBuilder
{
    private const string OutDir = "Assets/Prefabs/Level/Zone2";
    private const string TestScenePath = "Assets/Scenes/_WaterPlatformTest.unity";
    private const string ShotPath = @"D:\dev\Hamster-Adventures\_audit\2026-11-22\water_platform_preview.png";

    private const string SlabSprite = "Assets/Art/Level01/WaterSlices/Stone_10.png";
    private const string LedgeSprite = "Assets/Art/Level01/WaterSlices/Stone_20.png";
    private const string WaterSprite = "Assets/Art/Level01/ModularSlices/LakeWater.png";

    // доля от верха bbox, где начинается плоская площадка (измерено по альфе)
    private const float SlabFlatFromTop = 30f / 166f;
    private const float LedgeFlatFromTop = 17f / 125f;

    private const float SlabWidth = 5f;      // юнитов по умолчанию
    private const float LedgeWidth = 3.2f;

    [MenuItem("Tools/Хомяк/Зона II: префабы плит над водой")]
    public static void BuildFromMenu()
    {
        Build();
    }

    public static void Build()
    {
        Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "..", OutDir)));
        Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Assets/Scenes")));
        AssetDatabase.Refresh();

        GameObject slab = BuildWaterPlatform();
        GameObject ledge = BuildWaterLedge();
        if (slab == null || ledge == null)
        {
            Debug.LogError("[WaterPlatform] не удалось собрать префабы");
            EditorApplication.Exit(1);
            return;
        }

        BuildTestSceneAndShot();
        Debug.Log("[WaterPlatform] готово: " + OutDir + "/WaterPlatform.prefab, "
                  + OutDir + "/WaterLedge.prefab, тест-сцена " + TestScenePath + ", снимок " + ShotPath);
    }

    private static GameObject BuildWaterPlatform()
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SlabSprite);
        if (sprite == null)
        {
            Debug.LogError("[WaterPlatform] нет спрайта " + SlabSprite);
            return null;
        }

        float spriteWUnits = sprite.rect.width / sprite.pixelsPerUnit;   // 2.70
        float spriteHUnits = sprite.rect.height / sprite.pixelsPerUnit;  // 1.66
        float scale = SlabWidth / spriteWUnits;                          // 1.852
        float surfFromCenter = (spriteHUnits * 0.5f) - (spriteHUnits * SlabFlatFromTop); // юнитов в спрайте
        float visualY = -surfFromCenter * scale;

        GameObject root = new GameObject("WaterPlatform");
        var col = root.AddComponent<BoxCollider2D>();
        col.size = new Vector2(SlabWidth * 0.92f, 0.6f);
        col.offset = new Vector2(0f, -0.3f);

        GameObject vis = new GameObject("Visual");
        vis.transform.SetParent(root.transform, false);
        vis.transform.localPosition = new Vector3(0f, visualY, 0f);
        vis.transform.localScale = new Vector3(scale, scale, 1f);
        var sr = vis.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerName = "Ground";
        sr.sortingOrder = 12;

        return SavePrefab(root, OutDir + "/WaterPlatform.prefab");
    }

    private static GameObject BuildWaterLedge()
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(LedgeSprite);
        if (sprite == null)
        {
            Debug.LogError("[WaterPlatform] нет спрайта " + LedgeSprite);
            return null;
        }

        float spriteWUnits = sprite.rect.width / sprite.pixelsPerUnit;   // 1.85
        float spriteHUnits = sprite.rect.height / sprite.pixelsPerUnit;  // 2.18
        float scale = LedgeWidth / spriteWUnits;
        float surfFromCenter = (spriteHUnits * 0.5f) - (spriteHUnits * LedgeFlatFromTop);
        float visualY = -surfFromCenter * scale;

        GameObject root = new GameObject("WaterLedge");
        var col = root.AddComponent<BoxCollider2D>();
        col.size = new Vector2(LedgeWidth * 0.85f, 0.5f);
        col.offset = new Vector2(0f, -0.25f);

        GameObject vis = new GameObject("Visual");
        vis.transform.SetParent(root.transform, false);
        vis.transform.localPosition = new Vector3(0f, visualY, 0f);
        vis.transform.localScale = new Vector3(scale, scale, 1f);
        var sr = vis.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerName = "Ground";
        sr.sortingOrder = 12;

        return SavePrefab(root, OutDir + "/WaterLedge.prefab");
    }

    private static GameObject SavePrefab(GameObject root, string path)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("[WaterPlatform] префаб: " + path + (prefab != null ? " OK" : " ОШИБКА"));
        return prefab;
    }

    private static void BuildTestSceneAndShot()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // фон-небо
        GameObject camGo = new GameObject("PreviewCamera");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 6.5f;
        cam.transform.position = new Vector3(0f, 1f, -10f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.45f, 0.72f, 0.92f, 1f);

        // вода
        Sprite water = AssetDatabase.LoadAssetAtPath<Sprite>(WaterSprite);
        if (water != null)
        {
            var w = new GameObject("TestWater");
            var wsr = w.AddComponent<SpriteRenderer>();
            SetupSprite(wsr, water);
            wsr.sortingLayerName = "Ground";
            wsr.sortingOrder = 8;
            w.transform.position = new Vector3(0f, -0.37f - 1.435f, 0f);
            w.transform.localScale = new Vector3(2.2f, 1f, 1f);
        }

        // 4 экземпляра: две плиты (разные масштабы) и два уступа
        Place("WaterPlatform", new Vector3(-8.5f, 0.6f, 0f), 1f);
        Place("WaterPlatform", new Vector3(-1.5f, 0.2f, 0f), 0.75f);
        Place("WaterLedge", new Vector3(3.8f, 0.9f, 0f), 1f);
        Place("WaterLedge", new Vector3(7.4f, 0.1f, 0f), 1.3f);

        Directory.CreateDirectory(Path.GetDirectoryName(ShotPath));
        EditorSceneManager.SaveScene(scene, TestScenePath);
        AssetDatabase.Refresh();

        RenderShot(cam, ShotPath);
    }

    private static void Place(string prefabName, Vector3 pos, float scale)
    {
        string path = OutDir + "/" + prefabName + ".prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            Debug.LogError("[WaterPlatform] префаб не найден: " + path);
            return;
        }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = prefabName + "_Test";
        go.transform.position = pos;
        go.transform.localScale = new Vector3(scale, scale, 1f);

        // только для снимка: свой инстанс материала с текстурой спрайта,
        // иначе в превью все SpriteRenderer рисуются текстурой первого спрайта
        foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>())
        {
            SetupSprite(sr, sr.sprite);
            Debug.Log("[WaterPlatform] " + go.name + ": sprite=" + (sr.sprite != null ? sr.sprite.name : "null")
                      + " tex=" + (sr.sprite != null && sr.sprite.texture != null ? sr.sprite.texture.name : "null")
                      + " rect=" + (sr.sprite != null ? sr.sprite.rect.ToString() : "-")
                      + " ppu=" + (sr.sprite != null ? sr.sprite.pixelsPerUnit.ToString("0.0") : "-"));
        }
    }

    private static void SetupSprite(SpriteRenderer sr, Sprite s)
    {
        if (s == null) return;
        sr.sprite = s;
        Material src = sr.sharedMaterial != null ? sr.sharedMaterial : null;
        Material mat = src != null ? new Material(src) : new Material(Shader.Find("Sprites/Default"));
        mat.mainTexture = s.texture;
        sr.sharedMaterial = mat;
    }

    private static void RenderShot(Camera cam, string path)
    {
        const int W = 1440, H = 810;
        var rt = new RenderTexture(W, H, 24);
        RenderTexture prev = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        File.WriteAllBytes(path, ImageConversion.EncodeToPNG(tex));
        RenderTexture.active = prev;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        Debug.Log("[WaterPlatform] снимок: " + path + " (" + W + "x" + H + ")");
    }
}

