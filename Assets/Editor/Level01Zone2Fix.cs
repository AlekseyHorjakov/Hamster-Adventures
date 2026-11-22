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

    [MenuItem("Tools/Хомяк/Уровень: убрать платформы над водой и собрать подъём водопада")]
    public static void RebuildWaterfall()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 1. Удаляем свои же неудачные висящие платформы и чекпоинт в воде.
        foreach (string stale in new[]
                 {
                     "Z2Fix_WaterfallStep1", "Z2Fix_WaterfallStep2", "Z2Fix_WaterfallStep3",
                     "Z2Fix_WaterfallLedge", "Checkpoint_Переправа"
                 })
        {
            GameObject old = GameObject.Find(stale);
            if (old != null) Object.DestroyImmediate(old);
        }

        Transform rooms = GameObject.Find("Rooms").transform;
        Transform room10 = rooms.Find("Room_10_Waterfall");
        Transform room09 = rooms.Find("Room_09_Crossing");
        var level = Object.FindFirstObjectByType<LevelFlowController>();

        // 2. Подъём: сплошные блоки от воды до нужной высоты (ничего не висит в воздухе).
        SolidBlock(room10, "Z2Fix_Ascend_1", 358f, 365f, 4.8f);
        SolidBlock(room10, "Z2Fix_Ascend_2", 365f, 372f, 5.9f);
        SolidBlock(room10, "Z2Fix_Ascend_3", 372f, 379f, 7.0f);

        // 2а. «Невидимые» полы: CrossExit/FallBase/FallTop — коллайдеры без спрайтов.
        DressInvisibleFloors(room09, room10);

        // 2б. Разрыв достижимости на переправе: с моста (верх ≈0) на CrossExit (верх 4.0)
        // перепад 4.3 при пределе двойного прыжка 3.6 — раньше пройти было нельзя вообще.
        SolidBlock(room09, "Z2Fix_CrossStep", 343.5f, 348.2f, 2.0f);

        // 3. Чекпоинт «Переправа» — на твёрдой земле (FallBase, верх 4.0), а не над водой.
        RoomDefinition room09def = AssetDatabase.LoadAssetAtPath<RoomDefinition>("Assets/Level/Rooms/Zone2/Room_09.asset");
        CreateCheckpoint(room09, level, room09def, 4, "Переправа", 354f, 4f);

        Debug.Log("[Zone2Fix] платформы над водой убраны, подъём водопада сплошной 358-379, чекпоинт на земле x=354");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    /// <summary>
    /// Сплошной блок земли: сверху травяная кромка, ниже — заполнение.
    /// Высокий Tiled-спрайт повторяет траву по кругу («полоски»), поэтому верх и заполнение разделены.
    /// </summary>
    private static void SolidBlock(Transform parent, string name, float left, float right, float top)
    {
        GameObject old = GameObject.Find(name);
        if (old != null) Object.DestroyImmediate(old);

        const float bottom = -3f;
        const float topBand = 1.1f;
        float width = right - left;
        float height = top - bottom;
        if (height <= 0.2f) return;

        GameObject go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = new Vector3((left + right) * 0.5f, bottom + height * 0.5f, 0f);

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(width, height);

        Sprite grass = AssetDatabase.LoadAssetAtPath<Sprite>(SlicesPath + "/GroundTile_Long.png");
        Sprite fill = AssetDatabase.LoadAssetAtPath<Sprite>(SlicesPath + "/GroundFill_Tile.png");
        if (fill == null) fill = AssetDatabase.LoadAssetAtPath<Sprite>(SlicesPath + "/Ground_Soil_Tile.png");

        // ВАЖНО: SpriteDrawMode.Tiled не работает у спрайтов с Tight-мешем (объект просто не рисуется),
        // поэтому здесь Simple + масштаб — так надёжно видно и в редакторе, и в билде.
        if (grass != null)
        {
            GameObject topGo = new GameObject("Top");
            topGo.transform.SetParent(go.transform, false);
            topGo.transform.localPosition = new Vector3(0f, height * 0.5f - topBand * 0.5f, 0f);
            SpriteRenderer r = topGo.AddComponent<SpriteRenderer>();
            r.sprite = grass;
            r.sortingLayerName = "Ground";
            r.sortingOrder = 11;
            topGo.transform.localScale = new Vector3(width / Mathf.Max(0.01f, grass.bounds.size.x),
                topBand / Mathf.Max(0.01f, grass.bounds.size.y), 1f);
        }

        if (fill != null && height > topBand + 0.1f)
        {
            float fillHeight = height - topBand;
            GameObject fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(go.transform, false);
            fillGo.transform.localPosition = new Vector3(0f, -height * 0.5f + fillHeight * 0.5f, 0f);
            SpriteRenderer r = fillGo.AddComponent<SpriteRenderer>();
            r.sprite = fill;
            r.sortingLayerName = "Ground";
            r.sortingOrder = 10;
            fillGo.transform.localScale = new Vector3(width / Mathf.Max(0.01f, fill.bounds.size.x),
                fillHeight / Mathf.Max(0.01f, fill.bounds.size.y), 1f);
        }
    }

    /// <summary>
    /// Одевает «невидимые» полы комнат 09–10 (CrossExit, FallBase, FallTop) в землю:
    /// раньше игрок ходил по коллайдерам без спрайтов — отсюда «полоска в пустоте».
    /// </summary>
    private static void DressInvisibleFloors(Transform room09, Transform room10)
    {
        DressFloor("CrossExit", room09);
        DressFloor("FallBase", room10);
        DressFloor("FallTop", room10);
    }

    private static void DressFloor(string name, Transform parent)
    {
        GameObject floor = GameObject.Find(name);
        if (floor == null)
        {
            Debug.LogWarning("[Zone2Fix] не найден пол " + name);
            return;
        }

        if (floor.transform.childCount > 0 && floor.transform.Find("Fill") != null)
            return; // уже одет

        BoxCollider2D box = floor.GetComponent<BoxCollider2D>();
        if (box == null) return;

        Bounds b = box.bounds;
        float top = b.max.y;
        float left = b.min.x;
        float right = b.max.x;

        // Висячие полы на высоте (FallTop, верх 8) получаем в виде утёса, а не полоски.
        GameObject visual = new GameObject(name + "_Ground");
        if (parent != null) visual.transform.SetParent(parent, false);
        visual.transform.position = new Vector3((left + right) * 0.5f, top - 0.85f, 0f);

        Sprite grass = AssetDatabase.LoadAssetAtPath<Sprite>(SlicesPath + "/GroundTile_Long.png");
        if (grass == null) return;
        SpriteRenderer r = visual.AddComponent<SpriteRenderer>();
        r.sprite = grass;
        r.sortingLayerName = "Ground";
        r.sortingOrder = 11;
        visual.transform.localScale = new Vector3((right - left) / Mathf.Max(0.01f, grass.bounds.size.x),
            1.7f / Mathf.Max(0.01f, grass.bounds.size.y), 1f);

        Sprite fill = AssetDatabase.LoadAssetAtPath<Sprite>(SlicesPath + "/GroundFill_Tile.png");
        if (fill == null) return;
        GameObject fillGo = new GameObject("Fill");
        fillGo.transform.SetParent(visual.transform, false);
        fillGo.transform.localPosition = new Vector3(0f, -1.2f, 0f);
        SpriteRenderer fr = fillGo.AddComponent<SpriteRenderer>();
        fr.sprite = fill;
        fr.sortingLayerName = "Ground";
        fr.sortingOrder = 10;
        fillGo.transform.localScale = new Vector3(1f, 2.4f / Mathf.Max(0.01f, fill.bounds.size.y) * 1f, 1f);
    }

    [MenuItem("Tools/Хомяк/Зона II: снимки (щука, подъём, чекпоинт)")]
    public static void Shots()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Camera camera = Object.FindFirstObjectByType<Camera>();
        camera.aspect = 16f / 9f;
        GameObject hero = GameObject.Find("Hamster");

        var shots = new (string name, float x, float y, float size, float heroX, float heroY)[]
        {
            ("z2_pike", 346f, 4f, 10f, 344f, 3.6f),
            ("z2_ascent", 369f, 6f, 11f, 356f, 4.2f),
            ("z2_checkpoint", 354f, 5f, 9f, 352f, 4.2f)
        };

        System.IO.Directory.CreateDirectory("C:/Windows/Temp/zshots_z2");
        var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
        foreach (var shot in shots)
        {
            camera.orthographicSize = shot.size;
            camera.transform.position = new Vector3(shot.x, shot.y, -10f);
            if (hero != null) hero.transform.position = new Vector3(shot.heroX, shot.heroY, 0f);
            camera.targetTexture = rt;
            camera.Render();
            camera.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            tex.Apply();
            System.IO.File.WriteAllBytes("C:/Windows/Temp/zshots_z2/" + shot.name + ".png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
        camera.targetTexture = null;
        RenderTexture.active = null;
        rt.Release();
        Debug.Log("[Zone2Fix] снимки готовы");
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
