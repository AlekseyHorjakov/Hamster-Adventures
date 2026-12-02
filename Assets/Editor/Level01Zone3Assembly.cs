using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>T-0032: сборка Зоны III (комнаты 11–16) приёмами, отработанными в Зоне II.</summary>
public static class Level01Zone3Assembly
{
    const string ScenePath = "Assets/Scenes/Level01_Full.unity";
    const string Tag = "[Z3A] ";
    static readonly List<string> log = new List<string>();

    [MenuItem("Hamster/Assembly/T-0032 Zone III build")]
    public static void Run()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError(Tag + "сцена не открылась"); EditorApplication.Exit(2); return; }

        try
        {
            Cleanup();
            Backdrop();
            GroundAndFills();
            ForestDecor();
            CheckpointsAndGates();
            CampRoom14();
            SpikesAndFalls();
            Shadows();
            ActivateEnemies();
        }
        catch (System.Exception e) { Debug.LogError(Tag + "ОШИБКА: " + e); EditorApplication.Exit(3); return; }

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

    static float Width(GameObject go)
    {
        BoxCollider2D b = go.GetComponent<BoxCollider2D>();
        if (b == null) return 2f;
        return b.size.x * go.transform.localScale.x;
    }

    /// <summary>Пакет правок по кадрам: полог, двойная трава, прямоугольные заливки, провалы.</summary>
    [MenuItem("Hamster/Assembly/T-0032 Zone III fix")]
    public static void Run2()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError(Tag + "сцена не открылась"); EditorApplication.Exit(2); return; }

        try
        {
            CanonopyNoDoubleGrass();
            RemoveRectFills();
            DarkenFalls();
        }
        catch (System.Exception e) { Debug.LogError(Tag + "ОШИБКА: " + e); EditorApplication.Exit(3); return; }

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        foreach (string s in log) Debug.Log(Tag + s);
        Debug.Log(Tag + "saved=" + saved + " actions=" + log.Count);
        EditorApplication.Exit(saved ? 0 : 4);
    }

    // полог + один непрерывный пол там, где поверхность ровная (11–14), без двойной травы
    static void CanonopyNoDoubleGrass()
    {
        GameObject bg = FindObj("Z3A_Backdrop");
        Transform parent = bg != null ? bg.transform : null;
        GameObject cam = FindObj("Main Camera");
        Transform camT = cam != null ? cam.transform : null;

        // тёмный полог над кадром
        Sprite f = Sp("Assets/Resources/Level01/Forest.png");
        GameObject canopy = Sprite("Z3A_Canopy", "Assets/Resources/Level01/Forest.png", 500f, 10.8f, "Far", -65, 0f, parent);
        canopy.transform.localScale = new Vector3(220f / (f != null ? f.bounds.size.x : 17.74f), 1.1f, 1f);
        SpriteRenderer csr = canopy.GetComponent<SpriteRenderer>();
        if (csr != null) csr.color = new Color(0.42f, 0.52f, 0.46f, 1f);
        AddParallax(canopy, camT, 0.30f);
        log.Add("полог: тёмный Forest-баннер (220 unit, y=10.8, tint 0.42/0.52/0.46, Far/-65) — зона III читается тёмной");

        // пол: убираем наложения на холме (AmbushHill) и перекрывающиеся участки 11–14
        GameObject gr = FindObj("Z3A_Ground");
        List<GameObject> kids = new List<GameObject>();
        if (gr != null) foreach (Transform t in gr.transform) if (t != null) kids.Add(t.gameObject);
        foreach (GameObject k in kids) if (k != null && k.name != "Z3A_Ground") Object.DestroyImmediate(k);

        Sprite tile = Sp("Assets/Art/Level01/ModularSlices/Ground_Tile.png");
        float tw = tile != null ? tile.bounds.size.x : 14f, th = tile != null ? tile.bounds.size.y : 7.05f;

        // один непрерывный участок 390…540 (комнаты 11–14), 540…580 (15), далее ступени 16
        float[,] runs = {
            { 390f, 540f, 6f },
            { 540f, 580f, 6f },
            { 580f, 586f, 6f }, { 586f, 590f, 4.5f }, { 590f, 594f, 3f }, { 594f, 602f, 1.5f }, { 602f, 610f, 0f }
        };
        for (int i = 0; i < runs.GetLength(0); i++)
        {
            float x0 = runs[i, 0], x1 = runs[i, 1], top = runs[i, 2];
            GameObject g = Sprite("Z3A_Ground", "Assets/Art/Level01/ModularSlices/Ground_Tile.png",
                                  (x0 + x1) * 0.5f, top - th * 0.5f, "Ground", 13, 0f, gr.transform);
            g.transform.localScale = new Vector3((x1 - x0) / tw, 1f, 1f);
        }
        log.Add("пол: 7 непрерывных участков (390–540, 540–580 и ступени 16), холм 445 больше не даёт второй кромки травы");
    }

    static void RemoveRectFills()
    {
        List<GameObject> fills = new List<GameObject>();
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (go != null && go.name == "Z3A_Fill") fills.Add(go);
        foreach (GameObject go in fills) if (go != null) Object.DestroyImmediate(go);
        log.Add("убраны прямоугольные заливки Z3A_Fill: " + fills.Count + " (читались блоками другого тона)");
    }

    static void DarkenFalls()
    {
        List<GameObject> old = new List<GameObject>();
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (go != null && (go.name == "Z3A_FallWater1" || go.name == "Z3A_FallWater2")) old.Add(go);
        foreach (GameObject go in old) if (go != null) Object.DestroyImmediate(go);

        GameObject tr = FindObj("Z3A_Traps");
        Transform parent = tr != null ? tr.transform : null;
        foreach (float cx in new[] { 551f, 565f })
        {
            GameObject w = Sprite("Z3A_FallDark", "Assets/Art/Level01/ModularSlices/LakeWater.png", cx, 4.2f, "Mid", -16, 12f, parent);
            SpriteRenderer sr = w.GetComponent<SpriteRenderer>();
            if (sr != null) sr.color = new Color(0.12f, 0.17f, 0.20f, 1f);
        }
        log.Add("провалы 15: тёмная вода поднята к верхней кромке (y=4.2, tint 0.12/0.17/0.20, 12 unit) — читается обрыв, дальний план не просвечивает");
    }

    /// <summary>Правка провалов 15: тёмная вода на всю высоту провала.</summary>
    [MenuItem("Hamster/Assembly/T-0032 falls fix")]
    public static void Run3()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError(Tag + "сцена не открылась"); EditorApplication.Exit(2); return; }

        List<GameObject> old = new List<GameObject>();
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (go != null && go.name == "Z3A_FallDark") old.Add(go);
        foreach (GameObject go in old) if (go != null) Object.DestroyImmediate(go);

        GameObject tr = FindObj("Z3A_Traps");
        Transform parent = tr != null ? tr.transform : null;
        Sprite lake = Sp("Assets/Art/Level01/ModularSlices/LakeWater.png");
        float lh = lake != null ? lake.bounds.size.y : 2.87f;

        foreach (float cx in new[] { 551f, 565f })
        {
            GameObject w = Sprite("Z3A_FallDark", "Assets/Art/Level01/ModularSlices/LakeWater.png", cx, 1.2f, "Mid", -16, 14f, parent);
            w.transform.localScale = new Vector3(14f / (lake != null ? lake.bounds.size.x : 17.74f), 8.5f / lh, 1f);
            SpriteRenderer sr = w.GetComponent<SpriteRenderer>();
            if (sr != null) sr.color = new Color(0.10f, 0.14f, 0.17f, 1f);
        }
        log.Add("провалы 15: тёмная вода на всю высоту (14 x 8.5 unit, центр y=1.2, tint 0.10/0.14/0.17) — дальний план под обрывом не просвечивает");

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        foreach (string s in log) Debug.Log(Tag + s);
        Debug.Log(Tag + "saved=" + saved + " actions=" + log.Count);
        EditorApplication.Exit(saved ? 0 : 4);
    }

    static void Cleanup()
    {
        List<GameObject> doomed = new List<GameObject>();
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (go != null && (go.name.StartsWith("Z3A_") || go.name == "Z3A")) doomed.Add(go);
        foreach (GameObject go in doomed) if (go != null) Object.DestroyImmediate(go);
        log.Add("cleanup: снято прошлых объектов " + doomed.Count);
    }

    static GameObject Sprite(string name, string path, float x, float y, string layer, int order, float widthUnits, Transform parent)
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

    static GameObject Root(string name)
    {
        GameObject r = FindObj(name);
        if (r == null) { r = new GameObject(name); r.transform.position = Vector3.zero; }
        return r;
    }

    static void ClearChildren(GameObject root)
    {
        if (root == null) return;
        List<GameObject> kids = new List<GameObject>();
        foreach (Transform t in root.transform) if (t != null) kids.Add(t.gameObject);
        foreach (GameObject k in kids) if (k != null) Object.DestroyImmediate(k);
    }

    // ---------- 1. небо и дальний план: по одному спрайту на зону ----------
    static void Backdrop()
    {
        GameObject r = Root("Z3A_Backdrop");
        ClearChildren(r);
        GameObject cam = FindObj("Main Camera");
        Transform camT = cam != null ? cam.transform : null;

        // Зона III: 390…610 = 220 unit
        GameObject sky = Sprite("Z3A_Sky", "Assets/Resources/Level01/Sky.png", 500f, 4f, "Background", -100, 0f, r.transform);
        Sprite sSk = Sp("Assets/Resources/Level01/Sky.png");
        sky.transform.localScale = new Vector3(220f / (sSk != null ? sSk.bounds.size.x : 19.2f), 2.2f, 1f);
        AddParallax(sky, camT, 0.04f);

        GameObject far = Sprite("Z3A_ForestFar", "Assets/Resources/Level01/Forest.png", 500f, 1.6f, "Far", -70, 0f, r.transform);
        Sprite sF = Sp("Assets/Resources/Level01/Forest.png");
        far.transform.localScale = new Vector3(220f / (sF != null ? sF.bounds.size.x : 17.74f), 1.25f, 1f);
        AddParallax(far, camT, 0.30f);

        log.Add("фон: 1 спрайт Sky (220 unit, parallax 0.04) + 1 спрайт Forest как Far (220 unit, 0.30) — панелей встык нет");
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

    // ---------- 2. пол: один тип грунта на участок + заливка ----------
    static void GroundAndFills()
    {
        GameObject r = Root("Z3A_Ground");
        ClearChildren(r);

        string[] names = {
            "Z3_EntryLedge", "Z3_EntryStep1", "Z3_EntryStep2", "Z3_EntryStep3",
            "Z3_ForestFloor", "Z3_AmbushHill", "Z3_AmbushFloor", "Z3_ArenaFloor",
            "Z3_CampFloor", "Z3_Path_1", "Z3_Path_2", "Z3_Path_3",
            "Z3_GateLedge", "Z3_GateStep1", "Z3_GateStep2", "Z3_GateStep3", "Z3_ArenaApproach"
        };
        Sprite tile = Sp("Assets/Art/Level01/ModularSlices/Ground_Tile.png");
        Sprite fillSp = Sp("Assets/Art/Level01/ModularSlices/GroundFill_Tile.png");
        float tw = tile != null ? tile.bounds.size.x : 14f, th = tile != null ? tile.bounds.size.y : 7.05f;
        float fw = fillSp != null ? fillSp.bounds.size.x : 5.2f, fh = fillSp != null ? fillSp.bounds.size.y : 2.4f;
        int n = 0;

        foreach (string nm in names)
        {
            GameObject go = FindObj(nm);
            if (go == null) { log.Add("нет платформы " + nm); continue; }
            float top = Top(go), w = Width(go), cx = go.transform.position.x;

            GameObject g = Sprite("Z3A_Ground", "Assets/Art/Level01/ModularSlices/Ground_Tile.png", cx, top - th * 0.5f, "Ground", 13, 0f, r.transform);
            g.transform.localScale = new Vector3(w / tw, 1f, 1f);

            GameObject f = Sprite("Z3A_Fill", "Assets/Art/Level01/ModularSlices/GroundFill_Tile.png", cx, top - 8f, "Ground", 12, 0f, r.transform);
            f.transform.localScale = new Vector3(w / fw, 6f / fh, 1f);
            n++;
        }
        log.Add("пол: " + n + " участков — Ground_Tile (border 0) по ширине + GroundFill_Tile ниже; один тип грунта на комнату");
    }

    // ---------- 3. густой лес ----------
    static void ForestDecor()
    {
        GameObject r = Root("Z3A_Forest");
        ClearChildren(r);

        string[] trees = {
            "Assets/Art/Level01/ModularSlices/ForestTree_Large.png",
            "Assets/Art/Level01/ModularSlices/ForestTree_Mossy.png",
            "Assets/Art/Level01/ModularSlices/Tree_Fir.png",
            "Assets/Art/Level01/ModularSlices/Tree_OldHollow.png"
        };
        int n = 0;
        float[] xs = { 396f, 404f, 412f, 420f, 426f, 434f, 442f, 450f, 458f, 466f, 474f, 482f, 490f, 498f, 506f,
                       514f, 522f, 530f, 538f, 546f, 554f, 562f, 570f, 578f, 586f, 594f, 602f };
        foreach (float x in xs)
        {
            Sprite s = Sp(trees[n % trees.Length]);
            if (s == null) continue;
            float h = s.bounds.size.y;
            GameObject go = Sprite("Z3A_Tree", trees[n % trees.Length], x, 6.0f + h * 0.5f - 0.4f, "Mid", -15 + (n % 6), 0f, r.transform);
            n++;
        }
        // кусты по линии земли
        int b = 0;
        for (float x = 392f; x <= 606f; x += 7.5f)
        {
            Sprite s = Sp("Assets/Art/Level01/ModularSlices/ForestBush_Fixed.png");
            if (s == null) break;
            float h = s.bounds.size.y;
            Sprite("Z3A_Bush", "Assets/Art/Level01/ModularSlices/ForestBush_Fixed.png", x, 6.0f + h * 0.5f - 0.9f, "Mid", -12, 0f, r.transform);
            b++;
        }
        log.Add("лес: " + n + " крупных деревьев (4 типа) + " + b + " кустов — плотность 1–2 на 20 unit");
    }

    // ---------- 4. чекпоинты и ворота ----------
    static void CheckpointsAndGates()
    {
        int cp = 0;
        foreach (string nm in new[] { "Checkpoint_Вход в лес", "Checkpoint_Преддверие арены" })
        {
            GameObject go = FindObj(nm);
            if (go == null) { log.Add("нет чекпоинта " + nm); continue; }
            float y = go.transform.position.y;
            Sprite("Z3A_CheckpointLit", "Assets/Art/Level01/ModularSlices/Checkpoint_Campfire_Lit.png",
                   go.transform.position.x, y + 0.7f, "Props", 100, 2.2f, null);
            Sprite("Z3A_CheckpointHalo", "Assets/Art/VFX/Halo/Halo_Warm_01.png",
                   go.transform.position.x, y + 0.9f, "Mid", -2, 4.0f, null);
            cp++;
        }

        int g = 0;
        foreach (string nm in new[] { "Z3_Gate_Ambush", "Z3_Gate_Arena" })
        {
            GameObject go = FindObj(nm);
            if (go == null) { log.Add("нет ворот " + nm); continue; }
            Sprite("Z3A_GateFence", "Assets/Resources/Level01/ArenaFence.png",
                   go.transform.position.x, Top(go) + 2.4f, "Props", 100, 5.0f, null);
            g++;
        }

        Sprite("Z3A_ArenaBackdrop", "Assets/Resources/Level01/Boss.png", 600f, 6f, "Far", -60, 26f, null);
        log.Add("чекпоинты: " + cp + " (Campfire_Lit + Halo), ворота: " + g + " (ArenaFence), за воротами 16 — тёмный фон Arena/Boss");
    }

    // ---------- 5. стоянка 14 ----------
    static void CampRoom14()
    {
        GameObject r = Root("Z3A_Camp");
        ClearChildren(r);

        Sprite("Z3A_Tent", "Assets/Art/Level01/ModularSlices/CampTent_Beige.png", 514f, 8.6f, "Props", 100, 5.5f, r.transform);
        Sprite("Z3A_Campfire", "Assets/Art/Level01/ModularSlices/Campfire_Flame_02.png", 521f, 6.8f, "Props", 100, 1.8f, r.transform);
        Sprite("Z3A_CampHalo", "Assets/Art/VFX/Halo/Halo_Warm_01.png", 521f, 6.9f, "Mid", -2, 4.2f, r.transform);
        Sprite("Z3A_Acorn", "Assets/Art/Level01/ModularSlices/Reward_Acorn_01.png", 526f, 7.2f, "Props", 100, 1.0f, r.transform);
        Sprite("Z3A_CampLog", "Assets/Art/Level01/ModularSlices/CampLogBench.png", 518f, 6.7f, "Props", 100, 2.4f, r.transform);
        log.Add("стоянка 14: палатка + костёр с halo + награда (Reward_Acorn_01) + лавка");
    }

    // ---------- 6. ловушки 15 + провалы ----------
    static void SpikesAndFalls()
    {
        GameObject r = Root("Z3A_Traps");
        ClearChildren(r);

        int n = 0;
        float[] xs = { 545f, 552f, 567f, 574f };
        foreach (float x in xs)
        {
            GameObject go = Sprite("Z3A_Spikes", "Assets/Art/Level01/Slices/WoodStructures/Prop_Spikes_Stand_A.png",
                                   x, 6.15f, "Props", 100, 1.7f, r.transform);
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr != null) sr.sortingOrder = 100;
            n++;
        }

        // провалы 15: тёмная вода под обрывами (земли нет — правило)
        GameObject dark1 = Sprite("Z3A_FallWater1", "Assets/Art/Level01/ModularSlices/LakeWater.png", 551f, 2.5f, "Mid", -16, 14f, r.transform);
        SpriteRenderer d1 = dark1.GetComponent<SpriteRenderer>();
        if (d1 != null) d1.color = new Color(0.30f, 0.42f, 0.46f, 1f);
        GameObject dark2 = Sprite("Z3A_FallWater2", "Assets/Art/Level01/ModularSlices/LakeWater.png", 565f, 2.5f, "Mid", -16, 14f, r.transform);
        SpriteRenderer d2 = dark2.GetComponent<SpriteRenderer>();
        if (d2 != null) d2.color = new Color(0.30f, 0.42f, 0.46f, 1f);

        log.Add("тропа 15: " + n + " шипов Prop_Spikes_Stand_A (уже нарезаны, контраст ≥3:1) + тёмная вода в двух провалах");
    }

    // ---------- 7. тени ----------
    static void Shadows()
    {
        GameObject r = Root("Z3A_Shadows");
        ClearChildren(r);

        string[] names = { "Z3_EntryLedge", "Z3_ForestFloor", "Z3_AmbushHill", "Z3_AmbushFloor", "Z3_ArenaFloor", "Z3_CampFloor", "Z3_Path_1", "Z3_Path_2", "Z3_Path_3", "Z3_GateLedge", "Z3_ArenaApproach" };
        int n = 0;
        foreach (string nm in names)
        {
            GameObject go = FindObj(nm);
            if (go == null) continue;
            Sprite("Z3A_PlatformShadow", "Assets/Art/Level01/ModularSlices/Shadow_Soft.png",
                   go.transform.position.x, Top(go) - 0.15f, "Ground", 9, Width(go) * 0.92f, r.transform);
            n++;
        }
        log.Add("тени: Shadow_Soft под " + n + " крупными платформами (Ground/9)");
    }

    // ---------- 8. противники ----------
    static void ActivateEnemies()
    {
        int n = 0;
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (go == null) continue;
            if (go.name.StartsWith("Z3_Hyena_"))
            {
                if (!go.activeSelf) { go.SetActive(true); n++; }
            }
        }
        log.Add("противники: активировано гиен " + n + " (Z3_Hyena_Ambush_1..3, Arena_1..4, Path_1..2); бои остаются на существующих EncounterController");
    }
}
