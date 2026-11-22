using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Сборка ambient-эффектов и пены: материалы на аддитивном шейдере и 4 префаба.
/// Меню: Tools → Хомяк → VFX: вода и ambient.
///
/// Отдельный пункт «Вода: назначить материалы в открытой сцене» — его запускает владелец сцены:
/// скрипт проходит по объектам по именам и подставляет материалы, порядок отрисовки не меняет.
/// </summary>
public static class WaterAmbientVfxBuilder
{
    private const string PrefabFolder = "Assets/Prefabs/VFX";
    private const string MaterialFolder = "Assets/VFX/Materials";
    private const string AdditiveShader = "Hamster/VFX/AdditiveSprite";

    private const string FoamSprite = "Assets/Art/Level01/ModularSources/VFX/WaterSplash_Set_01.png";
    private const string DustSprite = "Assets/VFX/Art/ThrowVFX/air_wisp.png";
    private const string LeafSprite = "Assets/VFX/Art/ChargeVFX/embers_01.png";

    private const string LayerBelow = "Ground"; // Ground (4) < Characters (5): эффект всегда под героем
    private const int OrderFoam = 16;
    private const int OrderMist = 17;
    private const int OrderAmbient = 18;

    [MenuItem("Tools/Хомяк/VFX: вода и ambient")]
    public static void BuildAll()
    {
        EnsureFolder(PrefabFolder);

        Material foamMaterial = BuildAdditiveMaterial("Water_Foam", FoamSprite, new Color(0.92f, 0.98f, 1f, 1f), 1.6f);
        Material mistMaterial = BuildAdditiveMaterial("Water_Mist", "Assets/Art/Level01/WaterSlices/Mist_01.png",
            new Color(0.78f, 0.9f, 1f, 1f), 1.1f);

        Material dustMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/AirWisp.mat");
        Material leafMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/Ember.mat");

        if (foamMaterial != null)
            BuildFoam(foamMaterial);

        if (mistMaterial != null)
            BuildMist(mistMaterial);

        if (dustMaterial != null)
            BuildAmbient("VFX_AmbientDust", dustMaterial, DustSprite, 14, new Color(1f, 0.95f, 0.82f, 1f), 0.9f);
        else
            Debug.LogWarning("[WaterAmbientVfx] Нет материала AirWisp — VFX_AmbientDust пропущен.");

        if (leafMaterial != null)
            BuildAmbient("VFX_AmbientLeaves", leafMaterial, LeafSprite, 10, new Color(0.62f, 0.92f, 0.45f, 1f), 1.15f);
        else
            Debug.LogWarning("[WaterAmbientVfx] Нет материала Ember — VFX_AmbientLeaves пропущен.");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[WaterAmbientVfx] Готово: материалы и префабы в " + PrefabFolder);
    }

    // ---------------------------------------------------------------- пена

    private static void BuildFoam(Material material)
    {
        Sprite sprite = LoadSprite(FoamSprite);
        if (sprite == null)
            return;

        GameObject root = new GameObject("VFX_WaterFoam");
        WaterFoamVfx controller = root.AddComponent<WaterFoamVfx>();

        SpriteRenderer foam = CreateRenderer(root.transform, "Foam", sprite, material, LayerBelow, OrderFoam);
        foam.transform.localScale = new Vector3(1.6f, 0.7f, 1f);

        SetReference(controller, "foam", foam);
        SavePrefab(root, "VFX_WaterFoam");
    }

    // ---------------------------------------------------------------- дымка

    private static void BuildMist(Material material)
    {
        GameObject root = new GameObject("VFX_WaterMist");
        WaterMistVfx controller = root.AddComponent<WaterMistVfx>();

        string[] names = { "Mist_01", "Mist_03", "Mist_05" };
        SpriteRenderer[] puffs = new SpriteRenderer[names.Length];

        for (int i = 0; i < names.Length; i++)
        {
            Sprite sprite = LoadSprite("Assets/Art/Level01/WaterSlices/" + names[i] + ".png");
            if (sprite == null)
                continue;

            SpriteRenderer puff = CreateRenderer(root.transform, "Mist_" + i, sprite, material, LayerBelow, OrderMist);
            puff.transform.localPosition = new Vector3((i - 1) * 0.9f, i * 0.35f, 0f);
            puff.transform.localScale = Vector3.one * (1.1f + i * 0.25f);
            puff.color = new Color(1f, 1f, 1f, 0.5f);
            puffs[i] = puff;
        }

        SetArray(controller, "puffs", puffs.Where(p => p != null).ToArray());
        SavePrefab(root, "VFX_WaterMist");
    }

    // ---------------------------------------------------------------- ambient

    private static void BuildAmbient(string prefabName, Material material, string spritePath, int count,
        Color tint, float scale)
    {
        Sprite sprite = LoadSprite(spritePath);
        if (sprite == null)
            return;

        GameObject root = new GameObject(prefabName);
        AmbientParticleField field = root.AddComponent<AmbientParticleField>();

        SpriteRenderer[] particles = new SpriteRenderer[count];
        for (int i = 0; i < count; i++)
        {
            SpriteRenderer particle = CreateRenderer(root.transform, "P" + i.ToString("00"),
                sprite, material, LayerBelow, OrderAmbient);
            particle.color = new Color(tint.r, tint.g, tint.b, 0.4f);
            particle.transform.localScale = Vector3.one * (0.12f + Random.Range(0f, 0.16f) * scale);
            particles[i] = particle;
        }

        SetArray(field, "particles", particles);
        SavePrefab(root, prefabName);
    }

    // ---------------------------------------------------------------- назначение материалов в сцене

    /// <summary>
    /// Запускает владелец сцены: подставляет материалы воды по именам объектов.
    /// Порядок отрисовки не меняет, новые объекты не создаёт, отсутствующие имена просто пропускает.
    /// </summary>
    [MenuItem("Tools/Хомяк/Вода: назначить материалы в открытой сцене")]
    public static void AssignWaterMaterialsInOpenScene()
    {
        string[,] map =
        {
            { "Z2_WaterBody", "Water_DeepBody" },
            { "Z2_WaterSurface", "Water_LakeSurface" },
            { "WaterShore_Edge", "Water_FallEdge" },
            { "Z2_Waterfall", "Water_FallEdge" },
            { "Z2C_Cascade_1", "Water_FallEdge" },
            { "Z2C_Cascade_2", "Water_FallEdge" },
            { "Z2C_Cascade_3", "Water_FallEdge" }
        };

        int assigned = 0;

        for (int i = 0; i < map.GetLength(0); i++)
        {
            assigned += AssignByName(map[i, 0], map[i, 1]);
        }

        // Заплатки/lужи: у них в имени номер суффикса, поэтому ищем по префиксу.
        foreach (SpriteRenderer renderer in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
        {
            if (renderer == null || !renderer.name.StartsWith("Water_Patch"))
                continue;

            assigned += Assign(renderer, "Water_PatchSoft");
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("[WaterMaterials] Назначено материалов: " + assigned +
                  " (не забудь сохранить сцену: Ctrl+S)");
    }

    private static int AssignByName(string objectName, string materialName)
    {
        GameObject go = GameObject.Find(objectName);
        if (go == null)
        {
            Debug.LogWarning("[WaterMaterials] Объект не найден в открытой сцене: " + objectName);
            return 0;
        }

        int count = 0;
        foreach (SpriteRenderer renderer in go.GetComponentsInChildren<SpriteRenderer>(true))
            count += Assign(renderer, materialName);

        return count;
    }

    private static int Assign(SpriteRenderer renderer, string materialName)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/" + materialName + ".mat");
        if (material == null || renderer == null)
            return 0;

        renderer.sharedMaterial = material;
        EditorUtility.SetDirty(renderer);
        return 1;
    }

    // ---------------------------------------------------------------- утилиты

    private static Material BuildAdditiveMaterial(string name, string spritePath, Color tint, float intensity)
    {
        Shader shader = Shader.Find(AdditiveShader);
        if (shader == null)
        {
            Debug.LogError("[WaterAmbientVfx] Нет шейдера " + AdditiveShader);
            return null;
        }

        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(spritePath);
        if (texture == null)
        {
            Debug.LogWarning("[WaterAmbientVfx] Нет текстуры: " + spritePath);
            return null;
        }

        EnsureFolder(MaterialFolder);
        string path = MaterialFolder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        else if (material.shader != shader)
        {
            material.shader = shader;
        }

        material.SetTexture("_MainTex", texture);
        material.SetTextureScale("_MainTex", Vector2.one);
        material.SetTextureOffset("_MainTex", Vector2.zero);
        material.SetColor("_Color", tint);
        material.SetFloat("_Intensity", intensity);

        EditorUtility.SetDirty(material);
        Debug.Log("[WaterAmbientVfx] Материал: " + path);
        return material;
    }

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
            Debug.LogWarning("[WaterAmbientVfx] Спрайт не найден или не Sprite: " + path);

        return sprite;
    }

    private static void SetReference(Object target, string fieldName, Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(fieldName);

        if (property == null)
        {
            Debug.LogError("[WaterAmbientVfx] Нет поля " + fieldName + " у " + target.GetType().Name);
            return;
        }

        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetArray(Object target, string fieldName, Object[] values)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(fieldName);

        if (property == null)
        {
            Debug.LogError("[WaterAmbientVfx] Нет поля " + fieldName + " у " + target.GetType().Name);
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
        Debug.Log("[WaterAmbientVfx] Префаб: " + path);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        string leaf = Path.GetFileName(path);

        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);

        AssetDatabase.CreateFolder(parent, leaf);
    }
}
