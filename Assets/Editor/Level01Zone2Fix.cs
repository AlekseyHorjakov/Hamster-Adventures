using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Фикс проходимости Зоны II по итогам игры: зоны падения над водой (комнаты 08-10)
/// и подъём у водопада (комната 10), которого не было в сцене.
/// Идемпотентно, работает только со своими объектами Z2Fix_*.
/// </summary>
public static class Level01Zone2Fix
{
    private const string ScenePath = "Assets/Scenes/Level01_Full.unity";
    private const string SlicesPath = "Assets/Art/Level01/ModularSlices";

    [MenuItem("Tools/Хомяк/Зона II: фикс падений и подъёма у водопада")]
    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        foreach (string stale in new[]
                 {
                     "Z2Fix_FallZone_Water", "Z2Fix_WaterfallStep1", "Z2Fix_WaterfallStep2",
                     "Z2Fix_WaterfallStep3", "Z2Fix_WaterfallLedge"
                 })
        {
            GameObject old = GameObject.Find(stale);
            if (old != null) Object.DestroyImmediate(old);
        }

        var level = Object.FindFirstObjectByType<LevelFlowController>();
        Transform rooms = GameObject.Find("Rooms").transform;
        Transform room10 = rooms.Find("Room_10_Waterfall");
        Transform waterRoot = room10 != null ? room10 : rooms;

        // 1. Падение в воду: комнаты 08-09-10 (x 296..392) — раньше дыра от 298 до 390.
        GameObject fall = new GameObject("Z2Fix_FallZone_Water");
        fall.transform.SetParent(waterRoot, false);
        fall.transform.position = new Vector3(344f, -7f, 0f);
        BoxCollider2D fallBox = fall.AddComponent<BoxCollider2D>();
        fallBox.isTrigger = true;
        fallBox.size = new Vector2(96f, 8f);
        FallRespawnZone fallZone = fall.AddComponent<FallRespawnZone>();
        SerializedObject fallSo = new SerializedObject(fallZone);
        SerializedProperty levelProp = fallSo.FindProperty("level");
        if (levelProp != null) levelProp.objectReferenceValue = level;
        fallSo.ApplyModifiedPropertiesWithoutUndo();

        // 2. Подъём у водопада: ступени 359..378 вместо пустоты 358..380.
        Step(waterRoot, "Z2Fix_WaterfallStep1", 359f, 364f, 5f);
        Step(waterRoot, "Z2Fix_WaterfallStep2", 366.5f, 371f, 6f);
        Step(waterRoot, "Z2Fix_WaterfallStep3", 373.5f, 378f, 7f);

        Debug.Log("[Zone2Fix] зона падения x[296..392] y[-11..-3], ступени водопада 359-378");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Хомяк/Зона II: щука — масштаб 1.1, Animator, дистанция 8")]
    public static void FixPike()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject pike = GameObject.Find("Pike_CrossingGap");
        if (pike == null)
        {
            Debug.LogError("[Zone2Fix] Pike_CrossingGap не найден");
            return;
        }

        pike.transform.localScale = new Vector3(1.1f, 1.1f, 1f);

        // Кадры клипа Pike_Jump анимируют путь "Visual" — нужен дочерний объект с SpriteRenderer.
        Transform visualT = pike.transform.Find("Visual");
        SpriteRenderer rootRenderer = pike.GetComponent<SpriteRenderer>();
        if (visualT == null)
        {
            GameObject visualGo = new GameObject("Visual");
            visualGo.transform.SetParent(pike.transform, false);
            SpriteRenderer visualRenderer = visualGo.AddComponent<SpriteRenderer>();
            if (rootRenderer != null)
            {
                visualRenderer.sprite = rootRenderer.sprite;
                visualRenderer.sortingLayerName = rootRenderer.sortingLayerName;
                visualRenderer.sortingOrder = rootRenderer.sortingOrder;
                visualRenderer.flipX = rootRenderer.flipX;
                // Корневой рендерер оставляем как источник кадров-фолбэка, но скрываем,
                // чтобы рыба не рисовалась дважды.
                rootRenderer.enabled = false;
            }
            visualT = visualGo.transform;
        }

        Animator animator = pike.GetComponent<Animator>();
        if (animator == null)
            animator = pike.AddComponent<Animator>();
        RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            "Assets/Animations/Enemies/Pike/Pike.controller");
        if (controller != null)
            animator.runtimeAnimatorController = controller;
        else
            Debug.LogWarning("[Zone2Fix] Pike.controller не найден — щука останется на кадрах-фолбэке");

        PikeLeap leap = pike.GetComponent<PikeLeap>();
        if (leap != null)
        {
            SerializedObject so = new SerializedObject(leap);
            SetRef(so, "visual", visualT.GetComponent<SpriteRenderer>());
            SetRef(so, "animator", animator);
            SetFloat(so, "jumpDistance", 8f);
            SetFloat(so, "jumpHeight", 2.2f);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        Debug.Log("[Zone2Fix] щука: scale 1.1, Visual+Animator, jumpDistance 8.0");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Хомяк/Уровень: чекпоинты на переправе и стоянке")]
    public static void AddCheckpoints()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var level = Object.FindFirstObjectByType<LevelFlowController>();

        RoomDefinition room09 = AssetDatabase.LoadAssetAtPath<RoomDefinition>("Assets/Level/Rooms/Zone2/Room_09.asset");
        RoomDefinition room14 = AssetDatabase.LoadAssetAtPath<RoomDefinition>("Assets/Level/Rooms/Zone3/Room_14.asset");

        Transform r09 = GameObject.Find("Rooms").transform.Find("Room_09_Crossing");
        Transform r14 = GameObject.Find("Rooms").transform.Find("Room_14_Camp");

        CreateCheckpoint(r09, level, room09, 4, "Переправа", 318f, 2.0f);
        CreateCheckpoint(r14, level, room14, 5, "Стоянка", 520f, 6.0f);

        Debug.Log("[Zone2Fix] чекпоинты: Переправа (318, индекс 4), Стоянка (520, индекс 5)");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    private static void CreateCheckpoint(Transform parent, LevelFlowController level, RoomDefinition room,
        int index, string label, float x, float groundY)
    {
        string name = "Checkpoint_" + label;
        GameObject old = GameObject.Find(name);
        if (old != null) Object.DestroyImmediate(old);

        GameObject go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, groundY, 0f);

        Sprite baseSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Level01/ModularSlices/Checkpoint_Campfire_Unlit.png");
        GameObject baseVisual = new GameObject("Base");
        baseVisual.transform.SetParent(go.transform, false);
        baseVisual.transform.localPosition = new Vector3(0f, 0.72f, 0f);
        SpriteRenderer baseRenderer = baseVisual.AddComponent<SpriteRenderer>();
        baseRenderer.sprite = baseSprite;
        baseRenderer.sortingLayerName = "Props";
        baseRenderer.sortingOrder = 3;

        GameObject flame = new GameObject("Flame");
        flame.transform.SetParent(go.transform, false);
        flame.transform.localPosition = new Vector3(0f, 1.45f, 0f);
        SpriteRenderer flameRenderer = flame.AddComponent<SpriteRenderer>();
        flameRenderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Level01/ModularSlices/Campfire_Flame_01.png");
        flameRenderer.sortingLayerName = "Props";
        flameRenderer.sortingOrder = 4;
        flameRenderer.enabled = false;

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(3.2f, 2.6f);
        box.offset = new Vector2(0f, 1.1f);

        RoomCheckpoint checkpoint = go.AddComponent<RoomCheckpoint>();
        SerializedObject so = new SerializedObject(checkpoint);
        so.FindProperty("level").objectReferenceValue = level;
        so.FindProperty("room").objectReferenceValue = room;
        so.FindProperty("checkpointIndex").intValue = index;
        so.FindProperty("checkpointLabel").stringValue = label;
        so.FindProperty("flameRenderer").objectReferenceValue = flameRenderer;
        string[] names = { "Campfire_Flame_01", "Campfire_Flame_02", "Campfire_Flame_03",
                           "Campfire_Flame_04", "Campfire_Flame_05", "Campfire_Flame_06" };
        SerializedProperty frames = so.FindProperty("flameFrames");
        frames.arraySize = names.Length;
        for (int i = 0; i < names.Length; i++)
            frames.GetArrayElementAtIndex(i).objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Level01/ModularSlices/" + names[i] + ".png");
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetRef(SerializedObject so, string field, Object value)
    {
        SerializedProperty property = so.FindProperty(field);
        if (property != null)
            property.objectReferenceValue = value;
        else
            Debug.LogWarning("[Zone2Fix] нет поля " + field);
    }

    private static void SetFloat(SerializedObject so, string field, float value)
    {
        SerializedProperty property = so.FindProperty(field);
        if (property != null)
            property.floatValue = value;
        else
            Debug.LogWarning("[Zone2Fix] нет поля " + field);
    }

    private static void Step(Transform parent, string name, float left, float right, float top)    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3((left + right) * 0.5f, top - 0.35f, 0f);

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(right - left, 0.7f);

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SlicesPath + "/Platform_Wide_A.png");
        if (sprite == null)
            sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SlicesPath + "/GroundTile_Long.png");
        if (sprite == null)
            return;

        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerName = "Ground";
        renderer.sortingOrder = 12;
        renderer.drawMode = SpriteDrawMode.Tiled;
        renderer.size = new Vector2(right - left, 0.9f);

        // Односторонняя платформа: снизу можно запрыгнуть, сверху стоим.
        PlatformEffector2D effector = go.AddComponent<PlatformEffector2D>();
        effector.useOneWay = true;
        effector.useOneWayGrouping = true;
        effector.surfaceArc = 170f;
        box.usedByEffector = true;
    }
}
