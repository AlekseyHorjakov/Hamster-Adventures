using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Сборка Зоны III-IV: комнаты 11-18 (лес, стоянка, тропа, преддверие, арена, выход).
/// Идемпотентно: пересобирает только объекты комнат 11-18, комнаты 01-10 не трогает.
/// Правило: SpriteRenderer и Collider2D живут на ОДНОМ узле — коллайдер не может отстать от визуала.
/// </summary>
public static class Level01Zone3Art
{
    private const string ScenePath = "Assets/Scenes/Level01_Full.unity";
    private const string SlicesPath = "Assets/Art/Level01/ModularSlices";
    private const string RoomsPath = "Assets/Level/Rooms/Zone3";

    [MenuItem("Tools/Хомяк/Зона III: собрать комнаты 11-18")]
    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var level = Object.FindFirstObjectByType<LevelFlowController>();
        Transform roomsRoot = GameObject.Find("Rooms").transform;

        for (int id = 11; id <= 18; id++)
            RemoveAll(RoomRootName(id));
        RemoveObject("Z3_Backdrop");

        RoomDefinition room11 = EnsureRoom(11, "Вход в лес", 6f, 390f, 426f, "Спустись с водопада в лес.");
        RoomDefinition room12 = EnsureRoom(12, "Засада гиен", 6f, 426f, 464f, "Отбей засаду гиен.");
        RoomDefinition room13 = EnsureRoom(13, "Лесная арена", 6f, 464f, 506f, "Зачисти лесную арену.");
        RoomDefinition room14 = EnsureRoom(14, "Стоянка", 6f, 506f, 538f, "Передохни на стоянке.");
        RoomDefinition room15 = EnsureRoom(15, "Опасная тропа", 6f, 538f, 576f, "Пройди тропу над обрывами.");
        RoomDefinition room16 = EnsureRoom(16, "Преддверие арены", 0f, 576f, 610f, "Спустись к арене и сохранись.");
        RoomDefinition room17 = EnsureRoom(17, "Арена босса", 0f, 610f, 662f, "Победи босса.");
        RoomDefinition room18 = EnsureRoom(18, "Выход", 0f, 662f, 696f, "Дойди до финишных ворот.");
        WireLevelRooms(level);

        // --- Комната 11: спуск в лес + чекпоинт ---
        Transform r11 = Root(roomsRoot, 11, "Room_11_ForestEntry");
        Ground(r11, "Z3_EntryLedge", 389f, 398f, 8f, true);
        Ground(r11, "Z3_EntryStep1", 398f, 401f, 7.35f, true);
        Ground(r11, "Z3_EntryStep2", 401f, 404f, 6.7f, true);
        Ground(r11, "Z3_EntryStep3", 404f, 408f, 6.1f, true);
        Ground(r11, "Z3_ForestFloor", 408f, 426f, 6f, true);
        Trigger(r11, "Room_11_Trigger", 391f, 9f, level, room11);
        Checkpoint(r11, level, room11, 2, "Вход в лес", 414f, 6f);
        Tree(r11, "Z3_ForestTree_A", "ForestTree_Large", 412f, 6f);
        Tree(r11, "Z3_ForestTree_B", "Tree_Fir", 421f, 6f);

        // --- Комната 12: засада (3 гиены) ---
        Transform r12 = Root(roomsRoot, 12, "Room_12_Ambush");
        Ground(r12, "Z3_AmbushFloor", 426f, 464f, 6f, true);
        Ground(r12, "Z3_AmbushHill", 438f, 452f, 6.5f, false);
        Trigger(r12, "Room_12_Trigger", 428f, 9f, level, room12);
        GameObject g12 = Gate(r12, "Z3_Gate_Ambush", 463f, 8f);
        GameObject[] h12 =
        {
            Hyena(r12, "Z3_Hyena_Ambush_1", 432f, 6f, 426f, 462f),
            Hyena(r12, "Z3_Hyena_Ambush_2", 446f, 6.5f, 426f, 462f),
            Hyena(r12, "Z3_Hyena_Ambush_3", 458f, 6f, 426f, 462f)
        };
        Encounter(r12, level, room12, "Засада", 430f, 10f, 4f, 10f, h12, new[] { g12 });

        // --- Комната 13: лесная арена (4 гиены) ---
        Transform r13 = Root(roomsRoot, 13, "Room_13_ForestArena");
        Ground(r13, "Z3_ArenaFloor", 464f, 508f, 6f, true);
        Ground(r13, "Z3_ArenaEdge", 502f, 508f, 6.2f, false);
        Trigger(r13, "Room_13_Trigger", 466f, 9f, level, room13);
        GameObject g13 = Gate(r13, "Z3_Gate_Arena", 507f, 8f);
        GameObject[] h13 =
        {
            Hyena(r13, "Z3_Hyena_Arena_1", 474f, 6f, 464f, 506f),
            Hyena(r13, "Z3_Hyena_Arena_2", 486f, 6f, 464f, 506f),
            Hyena(r13, "Z3_Hyena_Arena_3", 496f, 6f, 464f, 506f),
            Hyena(r13, "Z3_Hyena_Arena_4", 480f, 6f, 464f, 506f)
        };
        Encounter(r13, level, room13, "Лесная арена", 468f, 10f, 4f, 10f, h13, new[] { g13 });

        // --- Комната 14: стоянка ---
        Transform r14 = Root(roomsRoot, 14, "Room_14_Camp");
        Ground(r14, "Z3_CampFloor", 506f, 540f, 6f, true);
        Trigger(r14, "Room_14_Trigger", 508f, 9f, level, room14);
        Prop(r14, "Z3_CampCrate", "CampCrate", 514f, 6f);
        Prop(r14, "Z3_CampLantern", "CampLantern_Classic", 520f, 6f);
        Reward(r14, "Z3_Reward_Acorn", "Reward_Acorn_02", 526f, 6.3f);
        Tree(r14, "Z3_CampTree", "Tree_Oak", 534f, 6f);

        // --- Комната 15: опасная тропа (2 ямы, 2 платформы, 2 гиены) ---
        Transform r15 = Root(roomsRoot, 15, "Room_15_DangerPath");
        Ground(r15, "Z3_Path_1", 538f, 548f, 6f, true);
        Ground(r15, "Z3_Path_2", 554f, 562f, 6f, true);
        Ground(r15, "Z3_Path_3", 568f, 578f, 6f, true);
        PitFloor(r15, "Z3_Pit_1_Floor", 548f, 554f);
        PitFloor(r15, "Z3_Pit_2_Floor", 562f, 568f);
        Platform(r15, "Z3_Path_Platform_1", 545.5f, 550f, 6.8f, "Platform_Small_A");
        Platform(r15, "Z3_Path_Platform_2", 560f, 564.5f, 7f, "Platform_Small_B");
        Platform(r15, "Z3_Path_Platform_3", 550f, 553.5f, 7.2f, "Platform_Medium_A");
        Trigger(r15, "Room_15_Trigger", 540f, 9f, level, room15);
        FallZone(r15, level, "Z3_Fall_Pit_1", 551f, -2f, 6f);
        FallZone(r15, level, "Z3_Fall_Pit_2", 565f, -2f, 6f);
        Hyena(r15, "Z3_Hyena_Path_1", 556f, 6f, 538f, 576f);
        Hyena(r15, "Z3_Hyena_Path_2", 572f, 6f, 538f, 576f);

        // --- Комната 16: преддверие арены + чекпоинт ---
        Transform r16 = Root(roomsRoot, 16, "Room_16_ArenaGate");
        Ground(r16, "Z3_GateLedge", 576f, 584f, 6f, true);
        Ground(r16, "Z3_GateStep1", 584f, 588f, 4.5f, true);
        Ground(r16, "Z3_GateStep2", 588f, 592f, 3f, true);
        Ground(r16, "Z3_GateStep3", 592f, 596f, 1.5f, true);
        Ground(r16, "Z3_ArenaApproach", 596f, 611f, 0f, true);
        Trigger(r16, "Room_16_Trigger", 578f, 9f, level, room16);
        Checkpoint(r16, level, room16, 3, "Преддверие арены", 604f, 0f);
        Prop(r16, "Z3_Fence_Left", "ArenaFence", 586f, 6f);
        Prop(r16, "Z3_Fence_Right", "ArenaFence", 608f, 0f);

        // --- Комната 17: арена босса ---
        Transform r17 = Root(roomsRoot, 17, "Room_17_BossArena");
        Ground(r17, "Z3_BossFloor", 609f, 663f, 0f, true);
        Trigger(r17, "Room_17_Trigger", 612f, 3f, level, room17);
        GameObject entryGate = Gate(r17, "Z3_Gate_BossEntry", 611f, 10f);
        GameObject exitGate = Gate(r17, "Z3_Gate_BossExit", 661f, 10f);
        GameObject bossSpawn = new GameObject("Z3_BossSpawn");
        bossSpawn.transform.SetParent(r17, false);
        bossSpawn.transform.position = new Vector3(638f, 0f, 0f);
        Encounter(r17, level, room17, "Босс", 614f, 4f, 4f, 9f,
            new GameObject[0], new[] { entryGate, exitGate });
        Debug.Log("[Zone3] арена 17 собрана, точка босса Z3_BossSpawn (638,0) — префаб HyenaBoss в проекте отсутствует");

        // --- Комната 18: выход и финиш ---
        Transform r18 = Root(roomsRoot, 18, "Room_18_Finish");
        Ground(r18, "Z3_FinishFloor", 662f, 697f, 0f, true);
        Trigger(r18, "Room_18_Trigger", 664f, 4f, level, room18);
        Prop(r18, "Z3_FinishGate", "FinishGate", 682f, 0f);
        FinishTrigger(r18, level, 694f, 6f);
        // Старая твёрдая граница Зоны I (x=390) перекрывала проход в лес: переносим в конец уровня.
        GameObject oldBoundary = GameObject.Find("ZoneOneEndBoundary");
        if (oldBoundary != null)
            oldBoundary.transform.position = new Vector3(699f, 12f, 0f);

        ZoneEndTrigger zoneEnd = Object.FindFirstObjectByType<ZoneEndTrigger>();
        if (zoneEnd != null)
        {
            zoneEnd.transform.position = new Vector3(694f, 6f, 0f);
            SerializedObject so = new SerializedObject(zoneEnd);
            SerializedProperty completed = so.FindProperty("completedRooms");
            if (completed != null) completed.intValue = 18;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(zoneEnd);
        }

        // Фон зоны III пока не трогаем: мат ForestMatte на слое Background перекрывает сцену целиком.
        // Компоновку фона делает 2D Artist через LevelArtController (см. AUDIO_GUIDELINES/аудит).

        Debug.Log("[Zone3] комнат=" + CountRoots() + " чекпоинтов=" +
                  Object.FindObjectsByType<RoomCheckpoint>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length +
                  " энкаунтеров=" +
                  Object.FindObjectsByType<EncounterController>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    // ---------- примитивы: коллайдер и спрайт на одном узле ----------

    private static Transform Root(Transform roomsRoot, int id, string name)
    {
        RemoveAll(name);
        GameObject go = new GameObject(name);
        go.transform.SetParent(roomsRoot, false);
        return go.transform;
    }

    private static string RoomRootName(int id) => "Room_" + id.ToString("00") + "_";

    private static GameObject Ground(Transform parent, string name, float left, float right, float top, bool withEdge)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3((left + right) * 0.5f, top - 0.5f, 0f);
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(right - left, 1f);

        // Земля как в Зоне I: тайл-полоса + массив заполнения ПОВЕРХ рваного низа + кромки-обрывы.
        // Раньше здесь была полоса высотой 1.7 без заполнения — отсюда «тонкая полоска в пустоте».
        Sprite tile = Load("GroundTile_Long");
        Sprite fill = Load("GroundFill_Tile");
        Sprite capLeft = Load("Ground_Cap_Left");
        Sprite capRight = Load("Ground_Cap_Right");
        if (tile == null || fill == null)
            return go;

        const float surfaceInset = 1.25f;
        float width = right - left;
        float tileHeight = tile.bounds.size.y;
        float centerY = top - tileHeight * 0.5f + surfaceInset;

        GameObject tileObject = new GameObject("Tile");
        tileObject.transform.SetParent(go.transform, false);
        tileObject.transform.position = new Vector3((left + right) * 0.5f, centerY, 0f);
        SpriteRenderer tileRenderer = tileObject.AddComponent<SpriteRenderer>();
        tileRenderer.sprite = tile;
        tileRenderer.drawMode = SpriteDrawMode.Tiled;
        tileRenderer.size = new Vector2(width + 0.2f, tileHeight);
        tileRenderer.sortingLayerName = "Ground";
        tileRenderer.sortingOrder = 10;

        if (capLeft != null)
        {
            GameObject cap = new GameObject("CapLeft");
            cap.transform.SetParent(go.transform, false);
            cap.transform.position = new Vector3(left + capLeft.bounds.size.x * 0.5f, centerY, 0f);
            SpriteRenderer r = cap.AddComponent<SpriteRenderer>();
            r.sprite = capLeft;
            r.sortingLayerName = "Ground";
            r.sortingOrder = 11;
        }
        if (capRight != null)
        {
            GameObject cap = new GameObject("CapRight");
            cap.transform.SetParent(go.transform, false);
            cap.transform.position = new Vector3(right - capRight.bounds.size.x * 0.5f, centerY, 0f);
            SpriteRenderer r = cap.AddComponent<SpriteRenderer>();
            r.sprite = capRight;
            r.sortingLayerName = "Ground";
            r.sortingOrder = 11;
        }

        GameObject fillObject = new GameObject("UndergroundFill");
        fillObject.transform.SetParent(go.transform, false);
        fillObject.transform.position = new Vector3((left + right) * 0.5f, top - 5.45f - 10f, 0f);
        SpriteRenderer fillRenderer = fillObject.AddComponent<SpriteRenderer>();
        fillRenderer.sprite = fill;
        fillRenderer.drawMode = SpriteDrawMode.Tiled;
        fillRenderer.size = new Vector2(width + 0.6f, 20f);
        fillRenderer.sortingLayerName = "Ground";
        fillRenderer.sortingOrder = 12;

        return go;
    }

    private static GameObject Platform(Transform parent, string name, float left, float right, float top, string spriteName)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3((left + right) * 0.5f, top - 0.25f, 0f);
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(right - left, 0.5f);

        Sprite sprite = Load(spriteName);
        if (sprite != null)
        {
            SpriteRenderer r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingLayerName = "Ground";
            r.sortingOrder = 12;
            r.drawMode = SpriteDrawMode.Tiled;
            r.size = new Vector2(right - left, 0.8f);
            go.transform.position = new Vector3((left + right) * 0.5f, top - 0.4f, 0f);
        }
        return go;
    }

    private static void PitFloor(Transform parent, string name, float left, float right)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3((left + right) * 0.5f, -2.4f, 0f);
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(right - left, 0.4f);
        Sprite sprite = Load("PitFloor");
        if (sprite != null)
        {
            SpriteRenderer r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingLayerName = "Ground";
            r.sortingOrder = 10;
        }
    }

    private static GameObject Gate(Transform parent, string name, float x, float height)
    {
        GameObject gate = new GameObject(name);
        gate.transform.SetParent(parent, false);
        gate.transform.position = new Vector3(x, height * 0.5f, 0f);
        BoxCollider2D box = gate.AddComponent<BoxCollider2D>();
        box.size = new Vector2(0.4f, height);
        gate.SetActive(false);
        return gate;
    }

    private static void Trigger(Transform parent, string name, float x, float y, LevelFlowController level, RoomDefinition room)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, y, 0f);
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(1f, 12f);
        RoomTrigger trigger = go.AddComponent<RoomTrigger>();
        SerializedObject so = new SerializedObject(trigger);
        so.FindProperty("level").objectReferenceValue = level;
        so.FindProperty("room").objectReferenceValue = room;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Checkpoint(Transform parent, LevelFlowController level, RoomDefinition room,
        int index, string label, float x, float groundY)
    {
        GameObject go = new GameObject("Checkpoint_" + label);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, groundY, 0f);

        GameObject visual = new GameObject("Base");
        visual.transform.SetParent(go.transform, false);
        visual.transform.localPosition = new Vector3(0f, 0.72f, 0f);
        SpriteRenderer baseRenderer = visual.AddComponent<SpriteRenderer>();
        baseRenderer.sprite = Load("Checkpoint_Campfire_Unlit");
        baseRenderer.sortingLayerName = "Props";
        baseRenderer.sortingOrder = 3;

        GameObject flame = new GameObject("Flame");
        flame.transform.SetParent(go.transform, false);
        flame.transform.localPosition = new Vector3(0f, 1.45f, 0f);
        SpriteRenderer flameRenderer = flame.AddComponent<SpriteRenderer>();
        flameRenderer.sprite = Load("Campfire_Flame_01");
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
            frames.GetArrayElementAtIndex(i).objectReferenceValue = Load(names[i]);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Encounter(Transform parent, LevelFlowController level, RoomDefinition room, string name,
        float x, float y, float width, float height, GameObject[] enemies, GameObject[] gates)
    {
        GameObject go = new GameObject("Encounter_" + name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, y, 0f);
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(width, height);

        EncounterController encounter = go.AddComponent<EncounterController>();
        SerializedObject so = new SerializedObject(encounter);
        so.FindProperty("level").objectReferenceValue = level;
        so.FindProperty("room").objectReferenceValue = room;
        so.FindProperty("encounterName").stringValue = name;
        SerializedProperty enemiesProp = so.FindProperty("enemies");
        enemiesProp.arraySize = enemies.Length;
        for (int i = 0; i < enemies.Length; i++)
            enemiesProp.GetArrayElementAtIndex(i).objectReferenceValue = enemies[i];
        SerializedProperty gatesProp = so.FindProperty("gates");
        gatesProp.arraySize = gates.Length;
        for (int i = 0; i < gates.Length; i++)
            gatesProp.GetArrayElementAtIndex(i).objectReferenceValue = gates[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject Hyena(Transform parent, string name, float x, float groundY, float minX, float maxX)
    {
        GameObject template = GameObject.Find("TrainingHyena_B");
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Hyena.prefab");
        if (template == null && prefab == null)
        {
            Debug.LogWarning("[Zone3] нет образца гиены — " + name + " не создан");
            return null;
        }
        GameObject hyena = template != null ? Object.Instantiate(template) : Object.Instantiate(prefab);
        hyena.name = name;
        hyena.transform.SetParent(parent, false);
        hyena.SetActive(false);
        Collider2D col = hyena.GetComponent<Collider2D>();
        float y = col != null ? groundY - col.bounds.min.y + hyena.transform.position.y : groundY;
        hyena.transform.position = new Vector3(x, y, 0f);

        var ai = hyena.GetComponent("HyenaAI");
        if (ai != null)
        {
            SerializedObject so = new SerializedObject(ai);
            SerializedProperty min = so.FindProperty("leashMinX");
            SerializedProperty max = so.FindProperty("leashMaxX");
            if (min != null) min.floatValue = minX;
            if (max != null) max.floatValue = maxX;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        return hyena;
    }

    private static void Prop(Transform parent, string name, string spriteName, float x, float groundY)
    {
        Sprite sprite = Load(spriteName);
        if (sprite == null) return;
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        SpriteRenderer r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingLayerName = "Props";
        r.sortingOrder = 5;
        PlaceOnGround(go, r, x, groundY);
    }

    /// <summary>Ставит объект так, чтобы низ его визуала стоял на groundY (пивот спрайта бывает снизу).</summary>
    private static void PlaceOnGround(GameObject go, SpriteRenderer renderer, float x, float groundY)
    {
        go.transform.position = new Vector3(x, groundY, 0f);
        float lift = groundY - renderer.bounds.min.y;
        go.transform.position = new Vector3(x, groundY + lift, 0f);
    }

    private static void Reward(Transform parent, string name, string spriteName, float x, float y)
    {
        Sprite sprite = Load(spriteName);
        if (sprite == null) return;
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, y, 0f);
        SpriteRenderer r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingLayerName = "Props";
        r.sortingOrder = 6;
        CircleCollider2D circle = go.AddComponent<CircleCollider2D>();
        circle.isTrigger = true;
        circle.radius = 0.45f;
        RewardPickup pickup = go.AddComponent<RewardPickup>();
        SerializedObject so = new SerializedObject(pickup);
        SerializedProperty amount = so.FindProperty("amount");
        if (amount != null) amount.intValue = 1;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Tree(Transform parent, string name, string spriteName, float x, float groundY)
    {
        Sprite sprite = Load(spriteName);
        if (sprite == null) return;
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        SpriteRenderer r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingLayerName = "Background";
        r.sortingOrder = 3;
        PlaceOnGround(go, r, x, groundY - 0.3f);
    }

    /// <summary>Лесной фон зоны III: один растянутый мат вместо синего неба.</summary>
    private static void Backdrop(Transform roomsRoot)
    {
        RemoveObject("Z3_Backdrop");
        Sprite sprite = Load("ForestMatte");
        if (sprite == null)
        {
            Debug.LogWarning("[Zone3] ForestMatte не найден — фон не добавлен");
            return;
        }
        GameObject go = new GameObject("Z3_Backdrop");
        go.transform.SetParent(roomsRoot, false);
        SpriteRenderer r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingLayerName = "Background";
        r.sortingOrder = -50;
        float width = 320f;   // 390..710 с запасом
        float height = 44f;
        go.transform.localScale = new Vector3(width / sprite.bounds.size.x, height / sprite.bounds.size.y, 1f);
        go.transform.position = new Vector3(550f, 12f, 0f);
    }

    private static void FallZone(Transform parent, LevelFlowController level, string name, float x, float y, float width)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, y, 0f);
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(width, 2.5f);
        FallRespawnZone zone = go.AddComponent<FallRespawnZone>();
        SerializedObject so = new SerializedObject(zone);
        SerializedProperty levelProp = so.FindProperty("level");
        if (levelProp != null) levelProp.objectReferenceValue = level;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void FinishTrigger(Transform parent, LevelFlowController level, float x, float y)
    {
        GameObject go = new GameObject("FinishTrigger");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, y, 0f);
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(1f, 12f);
        ZoneEndTrigger end = go.AddComponent<ZoneEndTrigger>();
        SerializedObject so = new SerializedObject(end);
        SerializedProperty levelProp = so.FindProperty("level");
        if (levelProp != null) levelProp.objectReferenceValue = level;
        SerializedProperty done = so.FindProperty("completedRooms");
        if (done != null) done.intValue = 18;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    [MenuItem("Tools/Хомяк/Зона III: снимки для проверки")]
    public static void Shots()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Camera camera = Object.FindFirstObjectByType<Camera>();
        camera.aspect = 16f / 9f;
        GameObject hero = GameObject.Find("Hamster");

        var shots = new (string name, float x, float y, float size, float heroX, float heroY)[]
        {
            ("z3_entry", 402f, 8f, 9f, 404f, 6.6f),
            ("z3_ambush", 445f, 9f, 10f, 436f, 6.2f),
            ("z3_path", 557f, 9f, 11f, 543f, 6.4f),
            ("z3_approach", 594f, 5f, 10f, 601f, 0.4f),
            ("z3_boss", 636f, 6f, 12f, 620f, 0.4f)
        };

        System.IO.Directory.CreateDirectory("C:/Windows/Temp/zshots3");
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
            System.IO.File.WriteAllBytes("C:/Windows/Temp/zshots3/" + shot.name + ".png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
        camera.targetTexture = null;
        RenderTexture.active = null;
        rt.Release();
        Debug.Log("[Zone3] снимки готовы");
    }

    // ---------- данные комнат ----------
    private static RoomDefinition EnsureRoom(int id, string displayName, float surfaceY,
        float minX, float maxX, string objective)
    {
        if (!AssetDatabase.IsValidFolder(RoomsPath))
            AssetDatabase.CreateFolder("Assets/Level/Rooms", "Zone3");

        string path = RoomsPath + "/Room_" + id.ToString("00") + ".asset";
        RoomDefinition room = AssetDatabase.LoadAssetAtPath<RoomDefinition>(path);
        if (room == null)
        {
            room = ScriptableObject.CreateInstance<RoomDefinition>();
            AssetDatabase.CreateAsset(room, path);
        }

        SerializedObject so = new SerializedObject(room);
        so.FindProperty("roomId").intValue = id;
        so.FindProperty("displayName").stringValue = displayName;
        so.FindProperty("zoneId").intValue = id >= 17 ? 4 : 3;
        so.FindProperty("zoneName").stringValue = id >= 17 ? "Финал" : "Густой лес";
        so.FindProperty("objective").stringValue = objective;
        so.FindProperty("cameraBoundsMin").vector2Value = new Vector2(minX, -6f);
        so.FindProperty("cameraBoundsMax").vector2Value = new Vector2(maxX, 22f);
        so.FindProperty("surfaceY").floatValue = surfaceY;
        so.FindProperty("worldMinX").floatValue = minX;
        so.FindProperty("worldMaxX").floatValue = maxX;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(room);
        AssetDatabase.SaveAssets();
        return room;
    }

    private static void WireLevelRooms(LevelFlowController level)
    {
        if (level == null) return;
        RoomDefinition[] rooms = Enumerable.Range(1, 18)
            .Select(id =>
            {
                string folder = id <= 5 ? "Assets/Level/Rooms/Zone1"
                    : id <= 10 ? "Assets/Level/Rooms/Zone2" : RoomsPath;
                return AssetDatabase.LoadAssetAtPath<RoomDefinition>(folder + "/Room_" + id.ToString("00") + ".asset");
            })
            .Where(room => room != null)
            .ToArray();

        SerializedObject so = new SerializedObject(level);
        SerializedProperty list = so.FindProperty("roomDefinitions");
        list.arraySize = rooms.Length;
        for (int i = 0; i < rooms.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = rooms[i];
        SerializedProperty start = so.FindProperty("startRoom");
        if (start.objectReferenceValue == null && rooms.Length > 0)
            start.objectReferenceValue = rooms[0];
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(level);
    }

    // ---------- утилиты ----------

    private static Sprite Load(string name)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SlicesPath + "/" + name + ".png");
        if (sprite != null) return sprite;
        sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Level01/" + name + ".png");
        return sprite;
    }

    private static int CountRoots()
    {
        return Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Count(t => t != null && t.name.StartsWith("Room_") && t.parent != null &&
                        t.parent.name == "Rooms");
    }

    private static void RemoveAll(string prefix)
    {
        GameObject rooms = GameObject.Find("Rooms");
        if (rooms == null) return;
        foreach (Transform child in rooms.transform.Cast<Transform>().ToArray())
            if (child.name.StartsWith(prefix))
                Object.DestroyImmediate(child.gameObject);
    }

    private static void RemoveObject(string name)
    {
        GameObject go = GameObject.Find(name);
        if (go != null) Object.DestroyImmediate(go);
    }
}
