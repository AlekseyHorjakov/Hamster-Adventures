using UnityEditor;
using UnityEngine;

/// <summary>
/// Собирает VFX трёхфазного босса: вспышку смены фазы, телеграф удара по земле и удар метеоритом.
/// Меню: Tools → Хомяк → Босс: VFX. Скрипт только создаёт/перезаписывает префабы в
/// Assets/Prefabs/VFX и не трогает сцену, геймплей и существующие материалы.
/// </summary>
public static class BossVfxBuilder
{
    private const string PrefabFolder = "Assets/Prefabs/VFX";

    private const string HulkVfxArt = "Assets/VFX/Art/HulkVFX/";
    private const string ThrowVfxArt = "Assets/VFX/Art/ThrowVFX/";
    private const string ChargeVfxArt = "Assets/VFX/Art/ChargeVFX/";
    private const string MaterialFolder = "Assets/VFX/Materials/";

    private const string LayerFx = "FX";
    private const string LayerGround = "Ground";

    [MenuItem("Tools/Хомяк/Босс: VFX")]
    public static void BuildAll()
    {
        EnsureFolder(PrefabFolder);

        BuildPhaseFlash();
        BuildGroundMarker();
        BuildMeteorImpact();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[BossVfxBuilder] Готово: 3 префаба в " + PrefabFolder);
    }

    // ---------------------------------------------------------------- вспышка фазы

    private static void BuildPhaseFlash()
    {
        Sprite ringSprite = LoadSprite(HulkVfxArt + "hulk_ring.png");
        Sprite flashSprite = LoadSprite(HulkVfxArt + "hulk_flash.png");
        Sprite sparkSprite = LoadSprite(ThrowVfxArt + "air_wisp.png");

        Material ringMat = LoadMaterial("HulkRing");
        Material flashMat = LoadMaterial("HulkFlash");
        Material sparkMat = LoadMaterial("AirWisp");

        if (ringSprite == null || flashSprite == null || sparkSprite == null ||
            ringMat == null || flashMat == null || sparkMat == null)
        {
            Debug.LogError("[BossVfxBuilder] VFX_BossPhaseFlash: не найдены спрайты или материалы.");
            return;
        }

        GameObject root = new GameObject("VFX_BossPhaseFlash");
        BossPhaseFlashVFX controller = root.AddComponent<BossPhaseFlashVFX>();

        SpriteRenderer ring = CreateRenderer(root.transform, "Ring", ringSprite, ringMat, LayerFx, 30);
        ring.transform.localScale = Vector3.one * 0.4f;

        SpriteRenderer flash = CreateRenderer(root.transform, "Flash", flashSprite, flashMat, LayerFx, 32);

        const int sparkCount = 8;
        SpriteRenderer[] sparks = new SpriteRenderer[sparkCount];
        for (int i = 0; i < sparkCount; i++)
        {
            SpriteRenderer spark = CreateRenderer(root.transform, "Spark_" + i.ToString("00"),
                sparkSprite, sparkMat, LayerFx, 34);

            float angle = i * (Mathf.PI * 2f / sparkCount);
            spark.transform.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 0.15f;
            spark.transform.localScale = Vector3.one * 0.45f;
            sparks[i] = spark;
        }

        SetObjectReference(controller, "ring", ring);
        SetObjectReference(controller, "flash", flash);
        SetObjectArray(controller, "sparks", sparks);

        SavePrefab(root, "VFX_BossPhaseFlash");
    }

    // ---------------------------------------------------------------- телеграф удара

    private static void BuildGroundMarker()
    {
        Sprite ringSprite = LoadSprite(HulkVfxArt + "hulk_ring.png");
        Sprite coreSprite = LoadSprite(HulkVfxArt + "hulk_aura.png");

        Material ringMat = LoadMaterial("HulkRing");
        Material coreMat = LoadMaterial("HulkAura");

        if (ringSprite == null || coreSprite == null || ringMat == null || coreMat == null)
        {
            Debug.LogError("[BossVfxBuilder] VFX_BossGroundMarker: не найдены спрайты или материалы.");
            return;
        }

        GameObject root = new GameObject("VFX_BossGroundMarker");
        BossGroundMarkerVFX controller = root.AddComponent<BossGroundMarkerVFX>();

        // Маркер силы удара стоит на земле под персонажами: слой Ground, высокий order,
        // чтобы кольцо было над тайлами пола, но под спрайтами героев и босса.
        SpriteRenderer core = CreateRenderer(root.transform, "Core", coreSprite, coreMat, LayerGround, 58);
        SpriteRenderer ring = CreateRenderer(root.transform, "Ring", ringSprite, ringMat, LayerGround, 60);

        SetObjectReference(controller, "ring", ring);
        SetObjectReference(controller, "core", core);

        SavePrefab(root, "VFX_BossGroundMarker");
    }

    // ---------------------------------------------------------------- метеорит

    private static void BuildMeteorImpact()
    {
        Sprite dustSprite = LoadSprite(HulkVfxArt + "hulk_pillar.png");
        Sprite waveSprite = LoadSprite(ThrowVfxArt + "air_impact_ring.png");
        Sprite flashSprite = LoadSprite(HulkVfxArt + "hulk_flash.png");
        Sprite debrisSprite = LoadSprite(ChargeVfxArt + "embers_01.png");

        Material dustMat = LoadMaterial("HulkPillar");
        Material waveMat = LoadMaterial("AirImpactRing");
        Material flashMat = LoadMaterial("HulkFlash");
        Material debrisMat = LoadMaterial("Ember");

        if (dustSprite == null || waveSprite == null || flashSprite == null || debrisSprite == null ||
            dustMat == null || waveMat == null || flashMat == null || debrisMat == null)
        {
            Debug.LogError("[BossVfxBuilder] VFX_BossMeteorImpact: не найдены спрайты или материалы.");
            return;
        }

        GameObject root = new GameObject("VFX_BossMeteorImpact");
        BossMeteorImpactVFX controller = root.AddComponent<BossMeteorImpactVFX>();

        SpriteRenderer dust = CreateRenderer(root.transform, "Dust", dustSprite, dustMat, LayerFx, 25);
        SpriteRenderer shockwave = CreateRenderer(root.transform, "Shockwave", waveSprite, waveMat, LayerGround, 62);
        SpriteRenderer flash = CreateRenderer(root.transform, "Flash", flashSprite, flashMat, LayerFx, 35);

        const int debrisCount = 8;
        SpriteRenderer[] debris = new SpriteRenderer[debrisCount];
        for (int i = 0; i < debrisCount; i++)
        {
            SpriteRenderer chunk = CreateRenderer(root.transform, "Debris_" + i.ToString("00"),
                debrisSprite, debrisMat, LayerFx, 28);

            float angle = i * (Mathf.PI * 2f / debrisCount) + Mathf.PI * 0.15f;
            chunk.transform.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 0.3f;
            chunk.transform.localScale = Vector3.one * Random.Range(0.28f, 0.42f);
            debris[i] = chunk;
        }

        SetObjectReference(controller, "dust", dust);
        SetObjectReference(controller, "shockwave", shockwave);
        SetObjectReference(controller, "flash", flash);
        SetObjectArray(controller, "debris", debris);

        SavePrefab(root, "VFX_BossMeteorImpact");
    }

    // ---------------------------------------------------------------- утилиты

    private static SpriteRenderer CreateRenderer(Transform parent, string name, Sprite sprite,
        Material material, string sortingLayer, int sortingOrder)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);

        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sharedMaterial = material;
        renderer.sortingLayerName = sortingLayer;
        renderer.sortingOrder = sortingOrder;

        return renderer;
    }

    private static Sprite LoadSprite(string path)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
            Debug.LogWarning("[BossVfxBuilder] Спрайт не найден или не импортирован как Sprite: " + path);

        return sprite;
    }

    private static Material LoadMaterial(string name)
    {
        string path = MaterialFolder + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
            Debug.LogWarning("[BossVfxBuilder] Материал не найден: " + path);

        return material;
    }

    private static void SetObjectReference(Object target, string fieldName, Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(fieldName);

        if (property == null)
        {
            Debug.LogError("[BossVfxBuilder] Нет поля '" + fieldName + "' у " + target.GetType().Name);
            return;
        }

        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetObjectArray(Object target, string fieldName, Object[] values)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(fieldName);

        if (property == null)
        {
            Debug.LogError("[BossVfxBuilder] Нет поля '" + fieldName + "' у " + target.GetType().Name);
            return;
        }

        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SavePrefab(GameObject root, string prefabName)
    {
        string path = PrefabFolder + "/" + prefabName + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        Debug.Log("[BossVfxBuilder] Префаб сохранён: " + path);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
        string leaf = System.IO.Path.GetFileName(path);

        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);

        AssetDatabase.CreateFolder(parent, leaf);
    }
}
