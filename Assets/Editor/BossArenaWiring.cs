using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Подключение префаба трёхфазного босса к арене 17 в Level01_Full.
/// Идемпотентно: пересоздаёт только экземпляр босса и ссылки на него в энкаунтере арены.
/// Комнаты 01-16 и 18 не трогает.
/// </summary>
public static class BossArenaWiring
{
    private const string ScenePath = "Assets/Scenes/Level01_Full.unity";
    private const string PrefabPath = "Assets/Prefabs/HyenaBoss.prefab";
    private const string InstanceName = "HyenaBoss_Arena";

    [MenuItem("Tools/Хомяк/Босс: подключить к арене 17")]
    public static void Wire()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogError("[BossArena] нет префаба " + PrefabPath + " — сначала собери его (Tools → Хомяк → Босс: собрать префаб)");
            return;
        }

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 1. Убираем прежний экземпляр (идемпотентность).
        foreach (GameObject existing in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (existing != null && existing.name == InstanceName)
                Object.DestroyImmediate(existing);
        }

        // 2. Точка появления на арене 17.
        GameObject spawn = GameObject.Find("Z3_BossSpawn");
        Vector3 position = spawn != null ? spawn.transform.position : new Vector3(638f, 0f, 0f);
        Transform parent = GameObject.Find("Room_17_BossArena")?.transform;

        GameObject boss = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        boss.name = InstanceName;
        if (parent != null)
            boss.transform.SetParent(parent, true);
        boss.transform.position = position;
        // Босс появляется только при входе игрока на арену (EncounterController включает врагов).
        boss.SetActive(false);

        // 3. Энкаунтер арены: единственный враг — босс, ворота входа/выхода.
        EncounterController[] encounters = Object.FindObjectsByType<EncounterController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        EncounterController arena = null;
        foreach (EncounterController candidate in encounters)
        {
            if (candidate != null && candidate.gameObject.name.Contains("Босс"))
            {
                arena = candidate;
                break;
            }
        }

        if (arena == null)
        {
            Debug.LogWarning("[BossArena] энкаунтер арены не найден, босс создан без привязки к воротам");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return;
        }

        SerializedObject so = new SerializedObject(arena);
        SerializedProperty enemies = so.FindProperty("enemies");
        enemies.arraySize = 1;
        enemies.GetArrayElementAtIndex(0).objectReferenceValue = boss;

        SerializedProperty gates = so.FindProperty("gates");
        gates.arraySize = 2;
        GameObject entryGate = FindInactive("Z3_Gate_BossEntry");
        GameObject exitGate = FindInactive("Z3_Gate_BossExit");
        gates.GetArrayElementAtIndex(0).objectReferenceValue = entryGate;
        gates.GetArrayElementAtIndex(1).objectReferenceValue = exitGate;
        // Ворота были чистыми коллайдерами без визуала — игрок упирался в невидимую стену.
        EnsureGateVisual(entryGate);
        EnsureGateVisual(exitGate);
        SerializedProperty level = so.FindProperty("level");
        if (level.objectReferenceValue == null)
            level.objectReferenceValue = Object.FindFirstObjectByType<LevelFlowController>();

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(arena);

        Debug.Log("[BossArena] босс подключён: " + InstanceName + " @ " + position +
                  ", энкаунтер: " + arena.gameObject.name);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    /// <summary>Даёт воротам видимый спрайт (иначе игрок упирается в невидимую стену).</summary>
    private static void EnsureGateVisual(GameObject gate)
    {
        if (gate == null)
            return;

        SpriteRenderer renderer = gate.GetComponent<SpriteRenderer>();
        if (renderer == null)
            renderer = gate.AddComponent<SpriteRenderer>();

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Level01/ModularSlices/ArenaFence.png");
        if (sprite == null)
            sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Level01/ArenaFence.png");
        if (sprite == null)
        {
            Debug.LogWarning("[BossArena] спрайт ArenaFence не найден — ворота останутся невидимыми");
            return;
        }

        BoxCollider2D box = gate.GetComponent<BoxCollider2D>();
        float height = box != null ? box.size.y : 10f;

        renderer.sprite = sprite;
        renderer.sortingLayerName = "Props";
        renderer.sortingOrder = 6;
        renderer.drawMode = SpriteDrawMode.Tiled;
        renderer.size = new Vector2(0.8f, height);
    }

    /// <summary>Ищет объект по имени, включая неактивные (ворота выключены до начала боя).</summary>
    private static GameObject FindInactive(string name)
    {
        foreach (GameObject candidate in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (candidate != null && candidate.name == name)
                return candidate;
        }
        Debug.LogWarning("[BossArena] не найден объект " + name);
        return null;
    }
}
