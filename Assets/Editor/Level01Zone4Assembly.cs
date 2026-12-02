using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>T-0034: Зона IV (17–18) + удлинение уровня до 748 (GD-004/015).</summary>
public static class Level01Zone4Assembly
{
    const string ScenePath = "Assets/Scenes/Level01_Full.unity";
    const string Tag = "[Z4A] ";
    static readonly List<string> log = new List<string>();

    [MenuItem("Hamster/Assembly/T-0034 Zone IV build")]
    public static void Run()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError(Tag + "сцена не открылась"); EditorApplication.Exit(2); return; }

        try
        {
            Cleanup();
            UpdateRoomAssets();
            ExtendGeometry();
            TriggersAndFinish();
            BuildBackdrop();
            BuildArenaVisuals();
            BuildExitRoom();
            Shadows();
        }
        catch (System.Exception e) { Debug.LogError(Tag + "ОШИБКА: " + e); EditorApplication.Exit(3); return; }

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        foreach (string s in log) Debug.Log(Tag + s);
        Debug.Log(Tag + "saved=" + saved + " actions=" + log.Count);
        EditorApplication.Exit(saved ? 0 : 4);
    }

    /// <summary>Доделка: ограды/ворота на линии земли, стык грунта в 18.</summary>
    [MenuItem("Hamster/Assembly/T-0034 zone IV fix")]
    public static void Run2()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError(Tag + "сцена не открылась"); EditorApplication.Exit(2); return; }

        int grounded = 0;
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (go == null) continue;
            if (go.name != "Z4A_FencePiece" && go.name != "Z4A_FinishGate") continue;
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) continue;
            float dy = 0f - sr.bounds.min.y;   // низ спрайта ровно на верх грунта (0)
            go.transform.position = new Vector3(go.transform.position.x, go.transform.position.y + dy, 0f);
            grounded++;
        }
        log.Add("ограды/ворота: " + grounded + " объектов опущены низом ровно на линию земли (y=0), сдвиг по фактическому bounds");

        foreach (string nm in new[] { "Z4A_ArenaGround", "Z4A_ExitGround" })
        {
            GameObject g = FindObj(nm);
            if (g == null) continue;
            SpriteRenderer sr = g.GetComponent<SpriteRenderer>();
            if (sr != null) sr.sortingOrder = 14;
            if (nm == "Z4A_ArenaGround") g.transform.localScale = new Vector3(88f / 14f, 1f, 1f);
            else
            {
                g.transform.localScale = new Vector3(56f / 14f, 1f, 1f);
                g.transform.position = new Vector3(722f, g.transform.position.y, 0f);
            }
        }
        log.Add("грунт 17/18: накрытия расширены (88 unit центр 652; 56 unit центр 722 = 694…750) и подняты на Ground/14 — стык в 18 уходит под финиш/за кадр");

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        foreach (string s in log) Debug.Log(Tag + s);
        Debug.Log(Tag + "saved=" + saved + " actions=" + log.Count);
        EditorApplication.Exit(saved ? 0 : 4);
    }

    // ---------- helpers ----------
    static GameObject FindObj(string n)
    {
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (go != null && go.name == n) return go;
        return null;
    }

    static Sprite Sp(string p)
    {
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(p);
        if (s == null) Debug.LogWarning(Tag + "нет спрайта " + p);
        return s;
    }

    static float Top(GameObject go)
    {
        BoxCollider2D b = go.GetComponent<BoxCollider2D>();
        if (b == null) return go.transform.position.y;
        return go.transform.position.y + b.offset.y * go.transform.localScale.y + b.size.y * go.transform.localScale.y * 0.5f;
    }

    static GameObject Root(string n)
    {
        GameObject r = FindObj(n);
        if (r == null) { r = new GameObject(n); r.transform.position = Vector3.zero; }
        return r;
    }

    static void ClearChildren(GameObject root)
    {
        if (root == null) return;
        List<GameObject> kids = new List<GameObject>();
        foreach (Transform t in root.transform) if (t != null) kids.Add(t.gameObject);
        foreach (GameObject k in kids) if (k != null) Object.DestroyImmediate(k);
    }

    static GameObject Mk(string name, string path, float x, float y, string layer, int order, float widthUnits, Transform parent)
    {
        GameObject go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, true);
        go.transform.position = new Vector3(x, y, 0f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Sp(path);
        sr.sortingLayerName = layer;
        sr.sortingOrder = order;
        if (widthUnits > 0f && sr.sprite != null && sr.sprite.bounds.size.x > 0.01f)
        {
            float k = widthUnits / sr.sprite.bounds.size.x;
            go.transform.localScale = new Vector3(k, k, 1f);
        }
        return go;
    }

    static void Cleanup()
    {
        List<GameObject> doomed = new List<GameObject>();
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (go != null && go.name.StartsWith("Z4A_")) doomed.Add(go);
        foreach (GameObject go in doomed) if (go != null) Object.DestroyImmediate(go);
        log.Add("cleanup: снято прошлых объектов " + doomed.Count);
    }

    // ---------- 1. RoomDefinition: 610…696 / 696…748 ----------
    static void UpdateRoomAssets()
    {
        EditRoom("Assets/Level/Rooms/Zone3/Room_17.asset", 610f, 696f);
        EditRoom("Assets/Level/Rooms/Zone3/Room_18.asset", 696f, 748f);
        log.Add("RoomDefinition: Room_17 = 610…696, Room_18 = 696…748 (worldMin/MaxX и cameraBounds обновлены)");
    }

    static void EditRoom(string path, float min, float max)
    {
        Object[] objs = AssetDatabase.LoadAllAssetsAtPath(path);
        if (objs == null || objs.Length == 0) { log.Add("нет ассета " + path); return; }
        foreach (Object o in objs)
        {
            SerializedObject so = new SerializedObject(o);
            SerializedProperty pMin = so.FindProperty("worldMinX");
            SerializedProperty pMax = so.FindProperty("worldMaxX");
            SerializedProperty cMin = so.FindProperty("cameraBoundsMin");
            SerializedProperty cMax = so.FindProperty("cameraBoundsMax");
            if (pMin == null || pMax == null) continue;
            pMin.floatValue = min; pMax.floatValue = max;
            if (cMin != null) cMin.vector2Value = new Vector2(min, -6f);
            if (cMax != null) cMax.vector2Value = new Vector2(max, 22f);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(o);
        }
    }

    // ---------- 2. геометрия: арена и выход до 748 ----------
    static void ExtendGeometry()
    {
        GameObject boss = FindObj("Z3_BossFloor");
        if (boss != null)
        {
            boss.transform.position = new Vector3(653f, -0.5f, 0f);
            BoxCollider2D b = boss.GetComponent<BoxCollider2D>();
            if (b != null) b.size = new Vector2(86f, 1f);
            log.Add("пол 17: Z3_BossFloor растянут на 610…696 (x=653, ширина 86, top 0)");
        }
        GameObject fin = FindObj("Z3_FinishFloor");
        if (fin != null)
        {
            fin.transform.position = new Vector3(722f, -0.5f, 0f);
            BoxCollider2D b = fin.GetComponent<BoxCollider2D>();
            if (b != null) b.size = new Vector2(52f, 1f);
            log.Add("пол 18: Z3_FinishFloor растянут на 696…748 (x=722, ширина 52, top 0)");
        }
        GameObject spawn = FindObj("Z3_BossSpawn");
        if (spawn != null) spawn.transform.position = new Vector3(653f, 0f, 0f);
    }

    // ---------- 3. триггеры и финиш ----------
    static void TriggersAndFinish()
    {
        GameObject r18 = FindObj("Room_18_Trigger");
        if (r18 != null) { r18.transform.position = new Vector3(696f, 4f, 0f); log.Add("Room_18_Trigger -> x=696 (граница комнат)"); }

        GameObject fin = FindObj("FinishTrigger");
        if (fin != null) { fin.transform.position = new Vector3(746f, 6f, 0f); log.Add("FinishTrigger -> x=746"); }

        GameObject dup = FindObj("ZoneOneEndTrigger");
        if (dup != null) { dup.SetActive(false); log.Add("ZoneOneEndTrigger (дубль финиша) -> SetActive(false)"); }

        GameObject bound = FindObj("ZoneOneEndBoundary");
        if (bound != null) { bound.transform.position = new Vector3(748.5f, 12f, 0f); log.Add("ZoneOneEndBoundary -> x=748.5 (конец уровня)"); }

        GameObject gExit = FindObj("Z3_Gate_BossExit");
        if (gExit != null)
        {
            gExit.transform.position = new Vector3(696f, 5f, 0f);
            gExit.SetActive(true);
            log.Add("Z3_Gate_BossExit -> x=696 (ворота между ареной и выходом), активированы");
        }
        GameObject gEntry = FindObj("Z3_Gate_BossEntry");
        if (gEntry != null) gEntry.SetActive(true);
    }

    // ---------- 4. фон: тёмный с бордовым, один спрайт на зону ----------
    static void BuildBackdrop()
    {
        GameObject r = Root("Z4A_Backdrop");
        ClearChildren(r);
        GameObject cam = FindObj("Main Camera");
        Transform camT = cam != null ? cam.transform : null;

        float w = 748f - 610f + 8f;   // 146 unit с запасом
        float cx = (610f + 748f) * 0.5f;

        Sprite sky = Sp("Assets/Resources/Level01/Sky.png");
        GameObject s1 = Mk("Z4A_Sky", "Assets/Resources/Level01/Sky.png", cx, 4f, "Background", -100, 0f, r.transform);
        s1.transform.localScale = new Vector3(w / (sky != null ? sky.bounds.size.x : 19.2f), 2.2f, 1f);
        SpriteRenderer s1r = s1.GetComponent<SpriteRenderer>();
        if (s1r != null) s1r.color = new Color(0.30f, 0.16f, 0.20f, 1f);   // тёмный бордовый
        AddParallax(s1, camT, 0.04f);

        Sprite forest = Sp("Assets/Resources/Level01/Forest.png");
        GameObject s2 = Mk("Z4A_Forest", "Assets/Resources/Level01/Forest.png", cx, 1.4f, "Far", -70, 0f, r.transform);
        s2.transform.localScale = new Vector3(w / (forest != null ? forest.bounds.size.x : 17.74f), 1.2f, 1f);
        SpriteRenderer s2r = s2.GetComponent<SpriteRenderer>();
        if (s2r != null) s2r.color = new Color(0.22f, 0.13f, 0.15f, 1f);   // тёмный силуэт
        AddParallax(s2, camT, 0.30f);

        log.Add("фон Зоны IV: 2 спрайта (Sky tint 0.30/0.16/0.20 + Forest tint 0.22/0.13/0.15) на 146 unit, бордовый тёмный тон, Boss.png НЕ используется");
    }

    static void AddParallax(GameObject go, Transform camT, float hz)
    {
        if (camT == null) return;
        ParallaxLayer pl = go.AddComponent<ParallaxLayer>();
        SerializedObject so = new SerializedObject(pl);
        so.FindProperty("cameraTransform").objectReferenceValue = camT;
        so.FindProperty("horizontalFactor").floatValue = hz;
        so.FindProperty("verticalFactor").floatValue = 0f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- 5. арена 17 ----------
    static void BuildArenaVisuals()
    {
        GameObject r = Root("Z4A_Arena");
        ClearChildren(r);

        Sprite tile = Sp("Assets/Art/Level01/ModularSlices/Ground_Tile.png");
        float tw = tile != null ? tile.bounds.size.x : 14f, th = tile != null ? tile.bounds.size.y : 7.05f;

        // земля арены и выхода — один тип грунта
        GameObject a = Mk("Z4A_ArenaGround", "Assets/Art/Level01/ModularSlices/Ground_Tile.png", 653f, -th * 0.5f, "Ground", 13, 0f, r.transform);
        a.transform.localScale = new Vector3(86f / tw, 1f, 1f);
        GameObject e = Mk("Z4A_ExitGround", "Assets/Art/Level01/ModularSlices/Ground_Tile.png", 722f, -th * 0.5f, "Ground", 13, 0f, r.transform);
        e.transform.localScale = new Vector3(52f / tw, 1f, 1f);

        // ограда по периметру (ворота 610 и 696 уже есть в сцене)
        int fences = 0;
        foreach (float x in new[] { 612f, 622f, 632f, 642f, 652f, 662f, 672f, 682f, 692f })
        {
            Mk("Z4A_FencePiece", "Assets/Resources/Level01/ArenaFence.png", x, 2.6f, "Props", 100, 4.2f, r.transform);
            fences++;
        }
        // знамёна
        int banners = 0;
        foreach (float x in new[] { 616f, 646f, 676f, 704f, 734f })
        {
            Mk("Z4A_Banner", "Assets/Art/Level01/ModularSlices/CampBanner_Paw.png", x, 4.4f, "Props", 101, 2.0f, r.transform);
            banners++;
        }
        log.Add("арена 17: земля на 610…696, оград " + fences + " (ArenaFence), знамён " + banners + " (CampBanner_Paw); спавн-точка Z3_BossSpawn остаётся пустой точкой (босс-префаба нет)");
    }

    // ---------- 6. выход 18 ----------
    static void BuildExitRoom()
    {
        GameObject r = FindObj("Z4A_Arena");
        Mk("Z4A_FinishGate", "Assets/Resources/Level01/FinishGate.png", 742f, 4.6f, "Props", 102, 8.0f, r.transform);
        Mk("Z4A_ExitBannerL", "Assets/Art/Level01/ModularSlices/CampBanner_Paw.png", 700f, 4.2f, "Props", 101, 2.0f, r.transform);
        Mk("Z4A_ExitBannerR", "Assets/Art/Level01/ModularSlices/CampBanner_Paw.png", 712f, 4.2f, "Props", 101, 2.0f, r.transform);
        log.Add("выход 18: земля 696…748 + FinishGate (x=742) + знамёна");
    }

    // ---------- 7. тени ----------
    static void Shadows()
    {
        GameObject r = FindObj("Z4A_Arena");
        foreach (float x in new[] { 616f, 646f, 676f, 706f, 736f })
            Mk("Z4A_Shadow", "Assets/Art/Level01/ModularSlices/Shadow_Soft.png", x, -0.1f, "Ground", 9, 5.5f, r.transform);
        log.Add("тени: Shadow_Soft под воротами/знамёнами (5 шт, Ground/9)");
    }
}
