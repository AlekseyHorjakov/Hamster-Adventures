using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// T-0027: сборка Зоны II (комнаты 06–10) + правки комнаты 05 и противников 01–03/08.
/// Идемпотентно: объекты, созданные этим скриптом, помечены префиксами Z2A_/Z2W_ и удаляются при повторном прогоне.
/// Запуск: Unity.exe -batchmode -quit -projectPath ... -executeMethod Level01Zone2Assembly.Run -logFile ...
/// </summary>
public static class Level01Zone2Assembly
{
    const string ScenePath = "Assets/Scenes/Level01_Full.unity";
    const string Tag = "[Z2A] ";

    static readonly List<string> log = new List<string>();

    [MenuItem("Hamster/Assembly/T-0027 Zone II pass")]
    public static void Run()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError(Tag + "не удалось открыть сцену");
            EditorApplication.Exit(2);
            return;
        }

        try
        {
            CleanupPreviousRun();
            BuildWaterPlane();
            RaiseZone2Platforms();
            BuildWaterfallRoom10();
            ShrinkWaterfallRoom05();
            DisablePike();
            RemoveCrossingCheckpoint();
            AddEnemiesFirstRooms();
            ApplyForegroundLayer();
        }
        catch (System.Exception e)
        {
            Debug.LogError(Tag + "ОШИБКА: " + e);
            EditorApplication.Exit(3);
            return;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();

        foreach (string line in log)
            Debug.Log(Tag + line);
        Debug.Log(Tag + "saved=" + saved + " actions=" + log.Count);
        EditorApplication.Exit(saved ? 0 : 4);
    }

    /// <summary>Итерация 2 по кадрам «до»: фон с параллаксом, чистка прямоугольной воды, туман водопада.</summary>
    [MenuItem("Hamster/Assembly/T-0027 Zone II pass 2")]
    public static void Run2()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError(Tag + "сцена не открылась"); EditorApplication.Exit(2); return; }

        try
        {
            DisableRectangularWater();
            FixWaterfallMist();
            BuildBackdrop();
            ExtendWaterDepth();
        }
        catch (System.Exception e) { Debug.LogError(Tag + "ОШИБКА: " + e); EditorApplication.Exit(3); return; }

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        foreach (string line in log) Debug.Log(Tag + line);
        Debug.Log(Tag + "saved=" + saved + " actions=" + log.Count);
        EditorApplication.Exit(saved ? 0 : 4);
    }

    /// <summary>Итерация 3: небо на всю высоту кадра, снятие «пуфов» тумана, перекрытие швов воды.</summary>
    [MenuItem("Hamster/Assembly/T-0027 Zone II pass 3")]
    public static void Run3()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError(Tag + "сцена не открылась"); EditorApplication.Exit(2); return; }

        int sky = 0, mist = 0, water = 0;
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (go.name == "Z2A_Bg_Sky")
            {
                go.transform.localScale = new Vector3(1.6f, 1.6f, 1f);
                Vector3 p = go.transform.position;
                go.transform.position = new Vector3(p.x, 7.0f, p.z);
                sky++;
            }
            else if (go.name.StartsWith("Z2A_MistPuff"))
            {
                Object.DestroyImmediate(go);
                mist++;
            }
            else if (go.name == "Z2A_WaterBody")
            {
                go.transform.localScale = new Vector3(1.06f, 1.06f, 1f);
                water++;
            }
        }
        log.Add("небо: " + sky + " панелей поднято на y=7 и увеличено x1.6 (полоса камеры сверху закрыта)");
        log.Add("туман: удалено пуфов " + mist + " (WS/Mist_* читаются как пятна; брызги остаются)");
        log.Add("вода: " + water + " блоков увеличены x1.06 — швы плитки перекрыты");

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        foreach (string line in log) Debug.Log(Tag + line);
        Debug.Log(Tag + "saved=" + saved + " actions=" + log.Count);
        EditorApplication.Exit(saved ? 0 : 4);
    }

    /// <summary>Итерация 4: убрать блоб-брызг, закрыть шов неба вторым рядом, смягчить сетку воды.</summary>
    [MenuItem("Hamster/Assembly/T-0027 Zone II pass 4")]
    public static void Run4()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError(Tag + "сцена не открылась"); EditorApplication.Exit(2); return; }

        int splash = 0, skyAdded = 0, water = 0;
        GameObject root = FindObj("Z2A_Backdrop");
        Transform bgRoot = root != null ? root.transform : null;

        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (go.name == "Z2A_Splash")
            {
                Object.DestroyImmediate(go);
                splash++;
            }
            else if (go.name == "Z2A_WaterBody")
            {
                go.transform.localScale = new Vector3(1.14f, 1.14f, 1f);
                Vector3 p = go.transform.position;
                float jitter = (Mathf.Round(p.x * 10f) % 2f == 0f) ? 0.12f : -0.12f;
                go.transform.position = new Vector3(p.x, p.y + jitter, p.z);
                water++;
            }
        }

        // второй ряд неба, смещённый на пол-панели — закрывает вертикальные швы
        Sprite sky = LoadSprite("Assets/Resources/Level01/Sky.png");
        float w = (sky != null ? sky.bounds.size.x : 19.2f) * 1.6f;
        for (float x = 48f + w * 0.5f; x < 390f; x += w)
        {
            GameObject go = CreateSprite("Z2A_Bg_Sky", "Assets/Resources/Level01/Sky.png", x, 7.2f, "Background", -101, 0f, bgRoot);
            go.transform.localScale = new Vector3(1.6f, 1.6f, 1f);
            skyAdded++;
        }

        log.Add("блоб-брызг Z2A_Splash удалён: " + splash);
        log.Add("второй ряд неба (order -101), панелей: " + skyAdded);
        log.Add("вода: " + water + " блоков -> scale 1.14 + вертикальный сдвиг ±0.12 (сетка мягче)");

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        foreach (string line in log) Debug.Log(Tag + line);
        Debug.Log(Tag + "saved=" + saved + " actions=" + log.Count);
        EditorApplication.Exit(saved ? 0 : 4);
    }

    /// <summary>Итерация 5 — пакет по вердикту Art Director (6 дефектов).</summary>
    [MenuItem("Hamster/Assembly/T-0027 AD fix pass")]
    public static void Run5()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError(Tag + "сцена не открылась"); EditorApplication.Exit(2); return; }

        try
        {
            FixSkySeam();
            RebuildWaterPlane();
            FixGladePit();
            AddGroundSeamPatches();
            KillFloatingMistAndReeds();
            FixRoom05Waterfall();
        }
        catch (System.Exception e) { Debug.LogError(Tag + "ОШИБКА: " + e); EditorApplication.Exit(3); return; }

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        foreach (string line in log) Debug.Log(Tag + line);
        Debug.Log(Tag + "saved=" + saved + " actions=" + log.Count);
        EditorApplication.Exit(saved ? 0 : 4);
    }

    // 1) небо: одна панорама на комнату, стыки уходят за кадр
    static void FixSkySeam()
    {
        int removed = 0;
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (go.name == "Z2A_Bg_Sky") { Object.DestroyImmediate(go); removed++; }

        GameObject bg = FindObj("Z2A_Backdrop");
        Transform parent = bg != null ? bg.transform : null;
        GameObject cam = FindObj("Main Camera");
        Transform camT = cam != null ? cam.transform : null;

        float[] centers = { 0f, 66f, 103f, 140f, 181f, 220f, 256f, 295f, 333f, 371f };
        foreach (float cx in centers)
        {
            GameObject go = CreateSprite("Z2A_Bg_Sky", "Assets/Resources/Level01/Sky.png", cx, 7.0f, "Background", -100, 0f, parent);
            go.transform.localScale = new Vector3(2.9f, 2.9f, 1f);
            if (camT != null)
            {
                ParallaxLayer pl = go.AddComponent<ParallaxLayer>();
                SerializedObject so = new SerializedObject(pl);
                so.FindProperty("cameraTransform").objectReferenceValue = camT;
                so.FindProperty("horizontalFactor").floatValue = 0.04f;
                so.FindProperty("verticalFactor").floatValue = 0f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        log.Add("небо: удалено панелей " + removed + ", поставлено 10 панорам по центру комнат (scale 2.9 = 55 unit), стыки за пределами кадра");
    }

    // 2) вода: крупные перекрывающиеся блоки вместо регулярной сетки
    static void RebuildWaterPlane()
    {
        int removed = 0;
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (go.name == "Z2A_WaterBody") { Object.DestroyImmediate(go); removed++; }

        GameObject w = FindObj("Z2A_WaterPlane");
        Transform parent = w != null ? w.transform : null;
        float step = 7.6f;
        int n = 0;
        foreach (float x in new[] { 205f, 212.6f, 220.2f, 227.8f, 235.4f, 243f, 250.6f, 258.2f, 265.8f, 273.4f,
                                    281f, 288.6f, 296.2f, 303.8f, 311.4f, 319f, 326.6f, 334.2f, 341.8f, 349.4f,
                                    357f, 364.6f, 372.2f, 379.8f, 387.4f })
        {
            GameObject go = CreateSprite("Z2A_WaterBody", "Assets/Art/Level01/ModularSlices/Water_Block.png", x, -3.4f, "Mid", -19, 0f, parent);
            go.transform.localScale = new Vector3(2.4f, 2.4f, 1f);
            if (n % 2 == 1)
            {
                SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
                if (sr != null) sr.flipX = true;
                go.transform.position = new Vector3(x, -3.25f, 0f);
            }
            n++;
        }
        log.Add("вода: удалено блоков " + removed + ", поставлено " + n + " перекрывающихся (scale 2.4 = 8.7x8.9 unit, шаг 7.6, flipX через один)");
    }

    // 3) яма 102–108: дно + стенки + тёмная подложка
    static void FixGladePit()
    {
        GameObject root = new GameObject("Z2A_PitGlade");
        root.transform.position = Vector3.zero;

        CreateSprite("Z2A_PitBackdrop", "Assets/Art/Level01/ModularSlices/Ground_Soil_Tile.png", 105f, -1.6f, "Ground", 7, 6.6f, root.transform);
        CreateSprite("Z2A_PitWallL", "Assets/Art/Level01/ModularSlices/Pit_Inner.png", 102.9f, -0.95f, "Ground", 9, 1.9f, root.transform);
        CreateSprite("Z2A_PitWallR", "Assets/Art/Level01/ModularSlices/Pit_Inner.png", 107.1f, -0.95f, "Ground", 9, 1.9f, root.transform);
        CreateSprite("Z2A_PitLipL", "Assets/Art/Level01/ModularSlices/Pit_U_Wide_A.png", 102.2f, -0.1f, "Ground", 10, 2.6f, root.transform);
        CreateSprite("Z2A_PitLipR", "Assets/Art/Level01/ModularSlices/Pit_U_Wide_B.png", 107.8f, -0.1f, "Ground", 10, 2.6f, root.transform);
        CreateSprite("Z2A_PitFloorTop", "Assets/Art/Level01/ModularSlices/PitFloor.png", 105f, -1.9f, "Ground", 11, 7.0f, root.transform);
        log.Add("яма 102–108: добавлены подложка, две стенки Pit_Inner, два скоса Pit_U_Wide_A/B и дно PitFloor");
    }

    // 4) швы грунта: накладки Ground_Seam_Patch по зоне I
    static void AddGroundSeamPatches()
    {
        GameObject root = FindObj("Z2A_SeamPatches");
        if (root == null) { root = new GameObject("Z2A_SeamPatches"); root.transform.position = Vector3.zero; }
        else foreach (Transform t in root.transform.Cast<Transform>().ToList()) Object.DestroyImmediate(t.gameObject);

        int n = 0;
        for (float x = 52f; x <= 200f; x += 6.4f)
        {
            GameObject go = CreateSprite("Z2A_Seam", "Assets/Art/Level01/ModularSlices/Ground_Seam_Patch.png", x, -3.5f, "Ground", 13, 6.6f, root.transform);
            if (n % 2 == 1) { SpriteRenderer sr = go.GetComponent<SpriteRenderer>(); if (sr != null) sr.flipX = true; }
            n++;
        }
        log.Add("швы грунта: " + n + " накладок Ground_Seam_Patch по 48…202 (Ground/13, шаг 6.4, flipX через один)");
    }

    // 5) декор в воздухе: туман и камыш над водой
    static void KillFloatingMistAndReeds()
    {
        int n = 0;
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (go.name == "Z2W_Mist") { go.SetActive(false); n++; continue; }
            if (go.name.StartsWith("Z2W_Reed") && go.transform.position.y > -0.5f) { go.SetActive(false); n++; }
        }
        log.Add("декор в воздухе: отключено " + n + " объектов (Z2W_Mist + камыш выше уровня воды)");
    }

    // 6) водопад 05: только перелив, без ухода под воду и без обреза полосы
    static void FixRoom05Waterfall()
    {
        GameObject wf = FindObj("Z2_Waterfall");
        if (wf != null)
        {
            wf.transform.position = new Vector3(181f, 4.9f, 0f);
            wf.transform.localScale = new Vector3(1.05f, 1.05f, 1f);
            log.Add("комната 05: водопад опущен/уменьшен — низ на y=0.3 (перелив над водой), не уходит под воду");
        }
        GameObject c1 = FindObj("Z2C_Cascade_1");
        GameObject c2 = FindObj("Z2C_Cascade_2");
        GameObject c3 = FindObj("Z2C_Cascade_3");
        if (c1 != null) c1.transform.position = new Vector3(176.5f, 3.9f, 0f);
        if (c2 != null) c2.transform.position = new Vector3(184.5f, 4.3f, 0f);
        if (c3 != null) c3.transform.position = new Vector3(186.5f, 5.0f, 0f);

        GameObject gap = new GameObject("Z2A_BridgeGapFill");
        gap.transform.position = Vector3.zero;
        CreateSprite("Z2A_BridgeGapSoil", "Assets/Art/Level01/ModularSlices/Ground_Soil_Tile.png", 180f, -3.2f, "Mid", -6, 34f, gap.transform);
        log.Add("комната 05: каскады подняты к переливу; под мостом добавлена грунтовая подложка (Mid/-6) — край панорамы не читается");
    }

    /// <summary>Итерация 6 (микро): снять накладки-«кусты» (читались как повтор) и вернуть чистый провал под мостом.</summary>
    [MenuItem("Hamster/Assembly/T-0027 AD fix cleanup")]
    public static void Run6()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError(Tag + "сцена не открылась"); EditorApplication.Exit(2); return; }

        int seam = 0, pit = 0;
        List<GameObject> targets = new List<GameObject>();
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (go == null) continue;
            if (go.name == "Z2A_SeamPatches" || go.name == "Z2A_PitBackdrop") targets.Add(go);
        }
        foreach (GameObject go in targets)
        {
            if (go == null) continue;
            if (go.name == "Z2A_SeamPatches") seam++; else pit++;
            Object.DestroyImmediate(go);
        }
        // дно ямы — только PitFloor на уровне коллайдера, без «подложки-пятна»
        GameObject floor = FindObj("Z2A_PitFloorTop");
        if (floor != null) floor.transform.position = new Vector3(105f, -1.95f, 0f);

        log.Add("снято накладок-«кустов» Ground_Seam_Patch: " + seam + " (читались как повторяющийся ряд)");
        log.Add("яма: убрана подложка-пятно (" + pit + "), дно PitFloor выровнено по -1.95");

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        foreach (string line in log) Debug.Log(Tag + line);
        Debug.Log(Tag + "saved=" + saved + " actions=" + log.Count);
        EditorApplication.Exit(saved ? 0 : 4);
    }

    /// <summary>Итерация 7: структурно — одна панорама неба на зону, один спрайт земли на участок, приёмная вода в 05.</summary>
    [MenuItem("Hamster/Assembly/T-0027 structural pass")]
    public static void Run7()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError(Tag + "сцена не открылась"); EditorApplication.Exit(2); return; }

        try
        {
            OneSkyPerZone();
            OneGroundSpritePerRun();
            Waterfall05ReceivingWater();
        }
        catch (System.Exception e) { Debug.LogError(Tag + "ОШИБКА: " + e); EditorApplication.Exit(3); return; }

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        foreach (string line in log) Debug.Log(Tag + line);
        Debug.Log(Tag + "saved=" + saved + " actions=" + log.Count);
        EditorApplication.Exit(saved ? 0 : 4);
    }

    // 1) небо: ОДИН спрайт на зону, растянутый по X
    static void OneSkyPerZone()
    {
        List<GameObject> old = new List<GameObject>();
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (go != null && go.name == "Z2A_Bg_Sky") old.Add(go);
        foreach (GameObject go in old) if (go != null) Object.DestroyImmediate(go);

        GameObject bg = FindObj("Z2A_Backdrop");
        if (bg == null) bg = new GameObject("Z2A_Backdrop");
        GameObject cam = FindObj("Main Camera");
        Transform camT = cam != null ? cam.transform : null;

        Sprite sky = LoadSprite("Assets/Resources/Level01/Sky.png");
        float baseW = sky != null ? sky.bounds.size.x : 19.2f;
        float baseH = sky != null ? sky.bounds.size.y : 10.8f;

        // зона I: −52…202 (254 unit), центр 75; зона II: 202…390 (188), центр 296
        MakeOneSky(bg.transform, camT, "Z2A_Sky_Zone1", 75f, 254f, baseW, baseH);
        MakeOneSky(bg.transform, camT, "Z2A_Sky_Zone2", 296f, 188f, baseW, baseH);

        log.Add("небо: удалено панелей " + old.Count + ", поставлено 2 спрайта — Зона I (x=75, 254 unit) и Зона II (x=296, 188 unit), растяжение по X, Y x2.2, parallax 0.04");
    }

    static void MakeOneSky(Transform parent, Transform camT, string name, float cx, float widthUnits, float baseW, float baseH)
    {
        GameObject go = CreateSprite(name, "Assets/Resources/Level01/Sky.png", cx, 4.0f, "Background", -100, 0f, parent);
        float sx = widthUnits / baseW;
        float sy = 2.2f * (baseH > 0f ? 1f : 1f);
        go.transform.localScale = new Vector3(sx, sy, 1f);
        if (camT != null)
        {
            ParallaxLayer pl = go.AddComponent<ParallaxLayer>();
            SerializedObject so = new SerializedObject(pl);
            so.FindProperty("cameraTransform").objectReferenceValue = camT;
            so.FindProperty("horizontalFactor").floatValue = 0.04f;
            so.FindProperty("verticalFactor").floatValue = 0f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    // 2) земля: ОДИН спрайт Ground_SingleLayer на непрерывный участок
    static void OneGroundSpritePerRun()
    {
        GameObject root = FindObj("Z2A_GroundRuns");
        if (root == null) { root = new GameObject("Z2A_GroundRuns"); root.transform.position = Vector3.zero; }
        else
        {
            List<GameObject> kids = new List<GameObject>();
            foreach (Transform t in root.transform) if (t != null) kids.Add(t.gameObject);
            foreach (GameObject k in kids) if (k != null) Object.DestroyImmediate(k);
        }

        // x0, x1, top — непрерывные участки пола Зоны I (эталон 0…48 не трогаем)
        float[,] runs = {
            { 48f, 102f, 0f },      // тропа + поляна до ямы
            { 108f, 122f, 1.5f },   // поляна после ямы (уступ)
            { 122f, 142f, 2f },     // тренировка до ямы
            { 149f, 160f, 2f },     // тренировка после ямы
            { 160f, 168f, 2f },     // вход на мост
            { 192f, 202f, 2f }      // выход с моста
        };
        Sprite layer = LoadSprite("Assets/Art/Level01/ModularSlices/Ground_SingleLayer.png");
        float w = layer != null ? layer.bounds.size.x : 21.71f;
        float h = layer != null ? layer.bounds.size.y : 7.05f;

        for (int i = 0; i < runs.GetLength(0); i++)
        {
            float x0 = runs[i, 0], x1 = runs[i, 1], top = runs[i, 2];
            float width = x1 - x0;
            float cx = (x0 + x1) * 0.5f;
            GameObject go = CreateSprite("Z2A_GroundRun", "Assets/Art/Level01/ModularSlices/Ground_SingleLayer.png",
                                          cx, top - h * 0.5f, "Ground", 13, 0f, root.transform);
            go.transform.localScale = new Vector3(width / w, 1f, 1f);
            log.Add("пол: участок " + x0 + "…" + x1 + " (top " + top + ") -> один Ground_SingleLayer, scale.x " + (width / w).ToString("0.00"));
        }
    }

    // 3) 05: приёмная вода под переливом
    static void Waterfall05ReceivingWater()
    {
        GameObject old = FindObj("Z2A_Fall05Pool");
        if (old != null) Object.DestroyImmediate(old);

        GameObject pool = new GameObject("Z2A_Fall05Pool");
        pool.transform.position = Vector3.zero;

        // полоса воды шириной 9 unit, верх на 0.9 (перелив кончается на 0.3 — уже в воде)
        GameObject water = CreateSprite("Z2A_Fall05Water", "Assets/Art/Level01/ModularSlices/LakeWater.png",
                                        181f, 0.55f, "Mid", -17, 0f, pool.transform);
        water.transform.localScale = new Vector3(9f / 17.74f, 0.32f, 1f);

        GameObject edge = CreateSprite("Z2A_Fall05Edge", "Assets/Art/Level01/ModularSlices/WaterShore_Edge.png",
                                       181f, -0.35f, "Mid", -16, 0f, pool.transform);
        edge.transform.localScale = new Vector3(9.5f / 8.29f, 0.30f, 1f);

        log.Add("комната 05: под переливом приёмная вода (LakeWater 9 unit, верх 0.9 + кромка WaterShore_Edge) — перелив кончается в воде");
    }

    /// <summary>Итерация 8 (финал Зоны II): вода одним Tiled-спрайтом на комнату, овалы, линия травы.</summary>
    [MenuItem("Hamster/Assembly/T-0027 final pass")]
    public static void Run8()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError(Tag + "сцена не открылась"); EditorApplication.Exit(2); return; }

        try
        {
            TiledWaterPerRoom();
            KillLakeBackdropOvals();
            GroundRunsWithBaseTile();
        }
        catch (System.Exception e) { Debug.LogError(Tag + "ОШИБКА: " + e); EditorApplication.Exit(3); return; }

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        foreach (string line in log) Debug.Log(Tag + line);
        Debug.Log(Tag + "saved=" + saved + " actions=" + log.Count);
        EditorApplication.Exit(saved ? 0 : 4);
    }

    // 1) вода: ОДИН tiled-спрайт на комнату (швов по построению нет)
    static void TiledWaterPerRoom()
    {
        List<GameObject> old = new List<GameObject>();
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (go != null && (go.name == "Z2A_WaterBody" || go.name == "Z2A_WaterSurface")) old.Add(go);
        foreach (GameObject go in old) if (go != null) Object.DestroyImmediate(go);

        GameObject wp = FindObj("Z2A_WaterPlane");
        if (wp == null) wp = new GameObject("Z2A_WaterPlane");

        float[,] rooms = {
            { 202f, 238f }, { 238f, 274f }, { 274f, 314f }, { 314f, 352f }, { 352f, 390f }
        };
        for (int i = 0; i < rooms.GetLength(0); i++)
        {
            float x0 = rooms[i, 0], x1 = rooms[i, 1];
            float cx = (x0 + x1) * 0.5f, width = x1 - x0;

            GameObject body = CreateSprite("Z2A_WaterBodyTiled", "Assets/Art/Level01/ModularSlices/Water_Block.png",
                                            cx, -4.1f, "Mid", -19, 0f, wp.transform);
            SpriteRenderer bsr = body.GetComponent<SpriteRenderer>();
            bsr.drawMode = SpriteDrawMode.Tiled;
            bsr.tileMode = SpriteTileMode.Continuous;
            bsr.size = new Vector2(width, 7.8f);

            GameObject surf = CreateSprite("Z2A_WaterSurfaceTiled", "Assets/Art/Level01/ModularSlices/LakeWater.png",
                                            cx, -0.15f, "Mid", -18, 0f, wp.transform);
            SpriteRenderer ssr = surf.GetComponent<SpriteRenderer>();
            ssr.drawMode = SpriteDrawMode.Tiled;
            ssr.tileMode = SpriteTileMode.Continuous;
            ssr.size = new Vector2(width, 1.1f);

            log.Add("вода комнаты " + x0 + "…" + x1 + ": один Tiled-блок (body " + width + "x7.8, surface " + width + "x1.1)");
        }
        log.Add("вода: удалено старых блоков " + old.Count + ", вместо них 5 tiled-блоков тела + 5 tiled-полос поверхности");
    }

    // 2) овалы в воздухе
    static void KillLakeBackdropOvals()
    {
        GameObject bd = FindObj("Z2W_LakeBackdrop");
        if (bd == null) { log.Add("Z2W_LakeBackdrop не найден"); return; }
        SpriteRenderer sr = bd.GetComponent<SpriteRenderer>();
        string spr = sr != null && sr.sprite != null ? sr.sprite.name : "?";
        Vector3 p = bd.transform.position;
        bd.SetActive(false);
        log.Add("овалы в воздухе: объект Z2W_LakeBackdrop (спрайт " + spr + ", x=" + p.x.ToString("0.0") + " y=" + p.y.ToString("0.0") + ", scale 10.4x2.5) — отключён");
    }

    // 3) линия травы: накладки тем же тайлом, что и базовый пол эталона
    static void GroundRunsWithBaseTile()
    {
        GameObject root = FindObj("Z2A_GroundRuns");
        if (root == null) { root = new GameObject("Z2A_GroundRuns"); root.transform.position = Vector3.zero; }
        else
        {
            List<GameObject> kids = new List<GameObject>();
            foreach (Transform t in root.transform) if (t != null) kids.Add(t.gameObject);
            foreach (GameObject k in kids) if (k != null) Object.DestroyImmediate(k);
        }

        float[,] runs = {
            { 48f, 102f, 0f }, { 108f, 122f, 1.5f }, { 122f, 142f, 2f },
            { 149f, 160f, 2f }, { 160f, 168f, 2f }, { 192f, 202f, 2f }
        };
        Sprite tileSp = LoadSprite("Assets/Art/Level01/ModularSlices/Ground_Tile.png");
        float w = tileSp != null ? tileSp.bounds.size.x : 14f;
        float h = tileSp != null ? tileSp.bounds.size.y : 7.05f;

        for (int i = 0; i < runs.GetLength(0); i++)
        {
            float x0 = runs[i, 0], x1 = runs[i, 1], top = runs[i, 2];
            float cx = (x0 + x1) * 0.5f, width = x1 - x0;
            GameObject go = CreateSprite("Z2A_GroundRun", "Assets/Art/Level01/ModularSlices/Ground_Tile.png",
                                          cx, top - h * 0.5f, "Ground", 13, 0f, root.transform);
            go.transform.localScale = new Vector3(width / w, 1f, 1f);
        }
        log.Add("линия травы: накладки переведены с Ground_SingleLayer (border 110/70/110/185 — из-за него вторая кромка) на базовый Ground_Tile эталона, 6 участков");
    }

    /// <summary>Итерация 9: вода — ОДИН растянутый спрайт на всю Зону II (Tiled повторял рисунок тайла).</summary>
    [MenuItem("Hamster/Assembly/T-0027 water single sprite")]
    public static void Run9()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError(Tag + "сцена не открылась"); EditorApplication.Exit(2); return; }

        List<GameObject> old = new List<GameObject>();
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (go != null && (go.name == "Z2A_WaterBodyTiled" || go.name == "Z2A_WaterSurfaceTiled")) old.Add(go);
        foreach (GameObject go in old) if (go != null) Object.DestroyImmediate(go);
        log.Add("вода: удалено tiled-объектов " + old.Count);

        GameObject wp = FindObj("Z2A_WaterPlane");
        if (wp == null) wp = new GameObject("Z2A_WaterPlane");

        Sprite block = LoadSprite("Assets/Art/Level01/ModularSlices/Water_Block.png");
        float bw = block != null ? block.bounds.size.x : 3.62f;
        float bh = block != null ? block.bounds.size.y : 3.72f;
        float zoneW = 188f, cx = 296f;

        GameObject body = CreateSprite("Z2A_WaterZone", "Assets/Art/Level01/ModularSlices/Water_Block.png",
                                        cx, -4.1f, "Mid", -19, 0f, wp.transform);
        body.transform.localScale = new Vector3(zoneW / bw, 7.8f / bh, 1f);

        Sprite lake = LoadSprite("Assets/Art/Level01/ModularSlices/LakeWater.png");
        float lw = lake != null ? lake.bounds.size.x : 17.74f;
        float lh = lake != null ? lake.bounds.size.y : 2.87f;
        GameObject surf = CreateSprite("Z2A_WaterZoneSurface", "Assets/Art/Level01/ModularSlices/LakeWater.png",
                                       cx, -0.15f, "Mid", -18, 0f, wp.transform);
        surf.transform.localScale = new Vector3(zoneW / lw, 1.1f / lh, 1f);

        log.Add("вода: 1 растянутый спрайт тела (188 x 7.8 unit) + 1 полоса поверхности (188 x 1.1) на всю Зону II — внутренних швов нет");

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        foreach (string line in log) Debug.Log(Tag + line);
        Debug.Log(Tag + "saved=" + saved + " actions=" + log.Count);
        EditorApplication.Exit(saved ? 0 : 4);
    }

    /// <summary>Итерация 10: провал под мостом без пола, стыки пола в 02/05, тени под островами.</summary>
    [MenuItem("Hamster/Assembly/T-0027 QA final")]
    public static void Run10()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError(Tag + "сцена не открылась"); EditorApplication.Exit(2); return; }

        try
        {
            BridgeGapNoFloor();
            GroundRunsFix();
            IslandShadows();
            Waterfall05Soften();
        }
        catch (System.Exception e) { Debug.LogError(Tag + "ОШИБКА: " + e); EditorApplication.Exit(3); return; }

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        foreach (string line in log) Debug.Log(Tag + line);
        Debug.Log(Tag + "saved=" + saved + " actions=" + log.Count);
        EditorApplication.Exit(saved ? 0 : 4);
    }

    // 1) под мостом 05: пола нет, только тёмная вода как глубина
    static void BridgeGapNoFloor()
    {
        GameObject gap = FindObj("Z2A_BridgeGapFill");
        if (gap != null) { Object.DestroyImmediate(gap); log.Add("комната 05: грунтовая подложка Z2A_BridgeGapFill удалена — под мостом пола нет (правило эталона)"); }

        GameObject old = FindObj("Z2A_BridgeGapDarkWater");
        if (old != null) Object.DestroyImmediate(old);

        GameObject dark = CreateSprite("Z2A_BridgeGapDarkWater", "Assets/Art/Level01/ModularSlices/Water_Block.png",
                                       180f, -4.6f, "Mid", -15, 26f, null);
        SpriteRenderer sr = dark.GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = new Color(0.28f, 0.36f, 0.45f, 1f);
        log.Add("комната 05: в провале тёмная вода (Water_Block, Mid/-15, цвет 0.28/0.36/0.45) — читается падение, не пол");
    }

    // 2) стыки пола: 02 — выше кадра, 05 — только длинный участок до моста
    static void GroundRunsFix()
    {
        GameObject root = FindObj("Z2A_GroundRuns");
        if (root == null) { root = new GameObject("Z2A_GroundRuns"); }
        else
        {
            List<GameObject> kids = new List<GameObject>();
            foreach (Transform t in root.transform) if (t != null) kids.Add(t.gameObject);
            foreach (GameObject k in kids) if (k != null) Object.DestroyImmediate(k);
        }

        // участки: 02/03 — высокий оверлей (низ ниже кадра), 05 — один участок до моста
        float[,] runs = { { 48f, 102f, 0f }, { 108f, 122f, 1.5f }, { 122f, 142f, 2f }, { 149f, 160f, 2f } };
        Sprite tileSp = LoadSprite("Assets/Art/Level01/ModularSlices/Ground_Tile.png");
        float w = tileSp != null ? tileSp.bounds.size.x : 14f;
        float h = tileSp != null ? tileSp.bounds.size.y : 7.05f;
        float stretchY = 2.0f;   // низ накрытия уходит ниже кадра (камера y=2 ortho 10 → низ −8)

        for (int i = 0; i < runs.GetLength(0); i++)
        {
            float x0 = runs[i, 0], x1 = runs[i, 1], top = runs[i, 2];
            float cx = (x0 + x1) * 0.5f, width = x1 - x0;
            GameObject go = CreateSprite("Z2A_GroundRun", "Assets/Art/Level01/ModularSlices/Ground_Tile.png",
                                          cx, top - h * stretchY * 0.5f, "Ground", 13, 0f, root.transform);
            go.transform.localScale = new Vector3(width / w, stretchY, 1f);
        }
        log.Add("пол: 4 участка (48–102, 108–122, 122–142, 149–160), scaleY 2.0 — низ накрытия ниже кадра; стойки 160–168 и 192–202 отданы базовому полу с кэпами (вертикальных швов нет)");
    }

    // 3) тени под островами/камнями (08, 10, 07)
    static void IslandShadows()
    {
        string[] targets = { "Island_2", "Island_3", "Island_Final", "Z2Fix_FallBase", "Z2Fix_Ascend_1", "Z2Fix_Ascend_2", "Z2Fix_Ascend_3", "Z2Fix_FallTop", "Stone_A", "Stone_B", "Stone_C", "StepStone_1", "StepStone_2", "ShoreStone" };
        int n = 0;
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (go == null) continue;
            if (System.Array.IndexOf(targets, go.name) < 0) continue;
            Transform old = go.transform.Find("Z2A_Shadow");
            if (old != null) continue;
            GameObject sh = new GameObject("Z2A_Shadow");
            sh.transform.SetParent(go.transform, false);
            SpriteRenderer sr = sh.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite("Assets/Art/Level01/ModularSlices/Shadow_Soft.png");
            sr.sortingLayerName = "Ground";
            sr.sortingOrder = 8;
            sr.color = new Color(0f, 0f, 0f, 0.45f);
            float width = 0f;
            BoxCollider2D box = go.GetComponent<BoxCollider2D>();
            if (box != null) width = box.size.x * go.transform.localScale.x;
            float sw = sr.sprite != null ? sr.sprite.bounds.size.x : 1f;
            float sx = width > 0f ? width / sw : 3f;
            sh.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            sh.transform.localScale = new Vector3(sx, Mathf.Max(0.35f, sx * 0.22f), 1f);
            n++;
        }
        log.Add("тени: Shadow_Soft поставлена под " + n + " объектов (острова 08, уступы 10, камни 07) — Ground/8, чёрный 45%");
    }

    // 4) водопад 05: мягче, без прямоугольной вставки
    static void Waterfall05Soften()
    {
        GameObject wf = FindObj("Z2_Waterfall");
        if (wf != null)
        {
            wf.transform.localScale = new Vector3(0.72f, 0.95f, 1f);
            wf.transform.position = new Vector3(181f, 4.55f, 0f);
            SpriteRenderer sr = wf.GetComponent<SpriteRenderer>();
            if (sr != null) sr.color = new Color(1f, 1f, 1f, 0.85f);
            log.Add("комната 05: водопад уже и мягче (scale 0.72x0.95, alpha 0.85) — прямоугольная вставка не читается");
        }
        GameObject c1 = FindObj("Z2C_Cascade_1");
        if (c1 != null) c1.transform.localScale = new Vector3(0.95f, 0.95f, 1f);
    }

    /// <summary>Итерация 11: откат растяжения по Y (вернуло вторую линию травы), закрытие низа накрытия грунтовой заливкой.</summary>
    [MenuItem("Hamster/Assembly/T-0027 ground fix2")]
    public static void Run11()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError(Tag + "сцена не открылась"); EditorApplication.Exit(2); return; }

        GameObject root = FindObj("Z2A_GroundRuns");
        if (root == null) { root = new GameObject("Z2A_GroundRuns"); }
        else
        {
            List<GameObject> kids = new List<GameObject>();
            foreach (Transform tr in root.transform) if (tr != null) kids.Add(tr.gameObject);
            foreach (GameObject k in kids) if (k != null) Object.DestroyImmediate(k);
        }

        float[,] runs = { { 48f, 102f, 0f }, { 108f, 122f, 1.5f }, { 122f, 142f, 2f }, { 149f, 160f, 2f } };
        Sprite tileSp = LoadSprite("Assets/Art/Level01/ModularSlices/Ground_Tile.png");
        Sprite soil = LoadSprite("Assets/Art/Level01/ModularSlices/Ground_Soil_Tile.png");
        float w = tileSp != null ? tileSp.bounds.size.x : 14f;
        float h = tileSp != null ? tileSp.bounds.size.y : 7.05f;
        float sw = soil != null ? soil.bounds.size.x : 16f;
        float sh = soil != null ? soil.bounds.size.y : 3.6f;

        for (int i = 0; i < runs.GetLength(0); i++)
        {
            float x0 = runs[i, 0], x1 = runs[i, 1], top = runs[i, 2];
            float cx = (x0 + x1) * 0.5f, width = x1 - x0;

            // кромка травы 1:1 — как у базового пола, без растяжения по Y
            GameObject go = CreateSprite("Z2A_GroundRun", "Assets/Art/Level01/ModularSlices/Ground_Tile.png",
                                          cx, top - h * 0.5f, "Ground", 13, 0f, root.transform);
            go.transform.localScale = new Vector3(width / w, 1f, 1f);

            // заливка ниже кромки: закрывает нижнюю границу накрытия, без травы
            GameObject fill = CreateSprite("Z2A_GroundFill", "Assets/Art/Level01/ModularSlices/Ground_Soil_Tile.png",
                                            cx, top - h - sh * 0.5f + 0.2f, "Ground", 12, 0f, root.transform);
            fill.transform.localScale = new Vector3(width / sw, 1f, 1f);
        }
        log.Add("пол: кромка снова 1:1 (без растяжения по Y — вторая линия травы не читается), под ней грунтовая заливка Ground_Soil_Tile, 4 участка");

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        foreach (string line in log) Debug.Log(Tag + line);
        Debug.Log(Tag + "saved=" + saved + " actions=" + log.Count);
        EditorApplication.Exit(saved ? 0 : 4);
    }

    /// <summary>Итерация 12: вода в провале 05 одним растянутым спрайтом, нижняя полоса 02 залита GroundFill_Tile, скала под водопадом.</summary>
    [MenuItem("Hamster/Assembly/T-0027 zone2 close")]
    public static void Run12()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError(Tag + "сцена не открылась"); EditorApplication.Exit(2); return; }

        try
        {
            BridgeGapWaterOneSprite();
            DeepFillForRuns();
            WaterfallRockBase();
        }
        catch (System.Exception e) { Debug.LogError(Tag + "ОШИБКА: " + e); EditorApplication.Exit(3); return; }

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        foreach (string line in log) Debug.Log(Tag + line);
        Debug.Log(Tag + "saved=" + saved + " actions=" + log.Count);
        EditorApplication.Exit(saved ? 0 : 4);
    }

    // 1) вода в провале 05 — один растянутый спрайт
    static void BridgeGapWaterOneSprite()
    {
        List<GameObject> old = new List<GameObject>();
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (go != null && (go.name == "Z2A_BridgeGapDarkWater" || go.name == "Z2A_BridgeGapWater")) old.Add(go);
        foreach (GameObject go in old) if (go != null) Object.DestroyImmediate(go);

        Sprite lake = LoadSprite("Assets/Art/Level01/ModularSlices/LakeWater.png");
        float lw = lake != null ? lake.bounds.size.x : 17.74f;
        float lh = lake != null ? lake.bounds.size.y : 2.87f;

        // провал 168…192 плюс запас под мостом: ширина 30, верх на 1.6 (0.4 ниже линии берега 2.0)
        GameObject water = CreateSprite("Z2A_BridgeGapWater", "Assets/Art/Level01/ModularSlices/LakeWater.png",
                                        180f, 0.35f, "Mid", -16, 0f, null);
        water.transform.localScale = new Vector3(30f / lw, 2.5f / lh, 1f);
        log.Add("комната 05: вода в провале — ОДИН растянутый LakeWater (30 x 2.5 unit, верх 1.6 = 0.4 ниже берега), блочной мозаики и кромок Water_Block нет");
    }

    // 2) 02: нижняя полоса другого тона закрыта растянутой заливкой
    static void DeepFillForRuns()
    {
        GameObject root = FindObj("Z2A_GroundFillDeep");
        if (root == null) { root = new GameObject("Z2A_GroundFillDeep"); root.transform.position = Vector3.zero; }
        else
        {
            List<GameObject> kids = new List<GameObject>();
            foreach (Transform tr in root.transform) if (tr != null) kids.Add(tr.gameObject);
            foreach (GameObject k in kids) if (k != null) Object.DestroyImmediate(k);
        }

        Sprite fill = LoadSprite("Assets/Art/Level01/ModularSlices/GroundFill_Tile.png");
        float fw = fill != null ? fill.bounds.size.x : 5.2f;
        float fh = fill != null ? fill.bounds.size.y : 2.4f;
        float[,] runs = { { 48f, 102f, 0f }, { 108f, 122f, 1.5f }, { 122f, 142f, 2f }, { 149f, 160f, 2f }, { 160f, 168f, 2f }, { 192f, 202f, 2f } };

        for (int i = 0; i < runs.GetLength(0); i++)
        {
            float x0 = runs[i, 0], x1 = runs[i, 1], top = runs[i, 2];
            float cx = (x0 + x1) * 0.5f, width = x1 - x0;
            GameObject go = CreateSprite("Z2A_DeepFill", "Assets/Art/Level01/ModularSlices/GroundFill_Tile.png",
                                          cx, top - 8f, "Ground", 12, 0f, root.transform);
            go.transform.localScale = new Vector3(width / fw, 6f / fh, 1f);
        }
        log.Add("пол 02–05: от y=top−5 до top−11 залито растянутым GroundFill_Tile (6 unit высотой, один спрайт на участок) — нижняя галька/полоса не читается");
    }

    // 3) водопад 05: скала-источник
    static void WaterfallRockBase()
    {
        GameObject old = FindObj("Z2A_Fall05Rock");
        if (old != null) Object.DestroyImmediate(old);
        GameObject root = new GameObject("Z2A_Fall05Rock");
        root.transform.position = Vector3.zero;

        CreateSprite("Z2A_Fall05Cliff", "Assets/Art/Level01/ModularSlices/Cliff_Chunk_A.png", 181f, 8.4f, "Mid", -14, 7.5f, root.transform);
        CreateSprite("Z2A_Fall05Cliff2", "Assets/Art/Level01/ModularSlices/Cliff_Chunk_B.png", 176.5f, 7.9f, "Mid", -14, 4.5f, root.transform);
        CreateSprite("Z2A_Fall05Cliff3", "Assets/Art/Level01/ModularSlices/Cliff_Chunk_C.png", 185.5f, 7.9f, "Mid", -14, 4.2f, root.transform);
        log.Add("комната 05: под верхней кромкой водопада поставлена скала (Cliff_Chunk_A/B/C, Mid/-14) — силуэт читается как водопад со скалы");
    }

    /// <summary>Итерация 13: откат «скалы» под водопадом 05 — она читалась плавающим куском земли.</summary>
    [MenuItem("Hamster/Assembly/T-0027 remove cliff")]
    public static void Run13()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError(Tag + "сцена не открылась"); EditorApplication.Exit(2); return; }

        GameObject rock = FindObj("Z2A_Fall05Rock");
        if (rock != null) { Object.DestroyImmediate(rock); log.Add("комната 05: «скала» Z2A_Fall05Rock удалена — Cliff_Chunk_* читались плавающим куском земли; BUG-021 остаётся S4"); }
        else log.Add("Z2A_Fall05Rock не найден");

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        foreach (string line in log) Debug.Log(Tag + line);
        Debug.Log(Tag + "saved=" + saved + " actions=" + log.Count);
        EditorApplication.Exit(saved ? 0 : 4);
    }

    static void DisableRectangularWater()
    {
        string[] kill = {
            "Water_Patch_A_222", "Water_Patch_B_245", "Water_Patch_C_259", "Water_Patch_D_285",
            "Z2W_WaterPlant_02_253", "Z2W_WaterPlant_03_264", "Z2W_WaterPlant_04_283",
            "Z2W_WaterPlant_05_296", "Z2W_WaterPlant_06_309",
            "Z2_FallTopGround_Fill"
        };
        int n = 0;
        foreach (string name in kill)
        {
            GameObject go = FindObj(name);
            if (go == null) { log.Add("нет объекта " + name); continue; }
            go.SetActive(false);
            n++;
        }
        log.Add("отключено прямоугольной воды/подводного декора/висящего грунта: " + n);
    }

    static void FixWaterfallMist()
    {
        GameObject m1 = FindObj("Z2A_Mist");
        GameObject m2 = FindObj("Z2A_Mist2");
        if (m1 != null) Object.DestroyImmediate(m1);
        if (m2 != null) Object.DestroyImmediate(m2);

        GameObject root = FindObj("Z2A_Waterfall_R10");
        Transform parent = root != null ? root.transform : null;
        for (int i = 0; i < 6; i++)
        {
            float x = 367.5f + i * 1.4f;
            float y = -0.15f + (i % 2) * 0.25f;
            CreateSprite("Z2A_MistPuff" + i, "Assets/Art/Level01/WaterSlices/Mist_0" + (i + 1) + ".png", x, y, "FX", 2, 2.6f, parent);
        }
        log.Add("туман водопада: 2 гигантских пуфа (scale 21/12) удалены, вместо них 6 пуфов по 2.6 unit");
    }

    static void ExtendWaterDepth()
    {
        GameObject root = FindObj("Z2A_WaterPlane");
        Transform parent = root != null ? root.transform : null;
        Sprite block = LoadSprite("Assets/Art/Level01/ModularSlices/Water_Block.png");
        float bw = block != null ? block.bounds.size.x : 3.62f;
        int n = 0;
        for (float x = 202f; x < 391f; x += bw * 0.97f)
        {
            CreateSprite("Z2A_WaterBody", "Assets/Art/Level01/ModularSlices/Water_Block.png", x, -5.4f, "Mid", -19, 0f, parent);
            n++;
        }
        log.Add("глубина воды: добавлен второй ряд Water_Block (y=-5.4), " + n + " шт");
    }

    static void BuildBackdrop()
    {
        GameObject cam = FindObj("Main Camera");
        Transform camT = cam != null ? cam.transform : null;

        GameObject root = new GameObject("Z2A_Backdrop");
        root.transform.position = Vector3.zero;

        AddPanels(root.transform, camT, "Assets/Resources/Level01/Sky.png", 48f, 202f, 5.0f, "Background", -100, 0.05f, 1.0f);
        AddPanels(root.transform, camT, "Assets/Resources/Level01/Sky.png", 202f, 390f, 5.0f, "Background", -100, 0.05f, 1.0f);
        AddPanels(root.transform, camT, "Assets/Resources/Level01/Mountains.png", 48f, 202f, 2.4f, "Background", -90, 0.15f, 1.0f);
        AddPanels(root.transform, camT, "Assets/Resources/Level01/Mountains.png", 202f, 390f, 2.4f, "Background", -90, 0.15f, 1.0f);
        AddPanels(root.transform, camT, "Assets/Resources/Level01/Forest.png", 48f, 202f, 1.8f, "Far", -70, 0.30f, 1.0f);
        AddPanels(root.transform, camT, "Assets/Resources/Level01/Lake.png", 202f, 390f, 2.0f, "Far", -70, 0.30f, 1.0f);

        log.Add("фон: Sky/Mountains/Forest для 48…202, Sky/Mountains/Lake для 202…390, с ParallaxLayer (0.05/0.15/0.30)");
    }

    static void AddPanels(Transform parent, Transform camT, string spritePath, float x0, float x1, float y,
                          string layer, int order, float parallax, float scaleMul)
    {
        Sprite s = LoadSprite(spritePath);
        if (s == null) return;
        float w = s.bounds.size.x * scaleMul;
        for (float x = x0; x < x1; x += w * 0.94f)
        {
            GameObject go = CreateSprite("Z2A_Bg_" + System.IO.Path.GetFileNameWithoutExtension(spritePath), spritePath, x, y, layer, order, 0f, parent);
            go.transform.localScale = new Vector3(scaleMul, scaleMul, 1f);
            if (camT != null)
            {
                ParallaxLayer pl = go.AddComponent<ParallaxLayer>();
                SerializedObject so = new SerializedObject(pl);
                so.FindProperty("cameraTransform").objectReferenceValue = camT;
                so.FindProperty("horizontalFactor").floatValue = parallax;
                so.FindProperty("verticalFactor").floatValue = 0f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }

    // ---------- helpers ----------

    static GameObject FindObj(string name)
    {
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (go.name == name) return go;
        return null;
    }

    static Sprite LoadSprite(string path)
    {
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null) Debug.LogWarning(Tag + "спрайт не найден: " + path);
        return s;
    }

    static float ColliderTop(GameObject go)
    {
        BoxCollider2D box = go.GetComponent<BoxCollider2D>();
        if (box == null) return go.transform.position.y;
        return go.transform.position.y + go.transform.localScale.y * box.offset.y + box.size.y * go.transform.localScale.y * 0.5f;
    }

    static void SetColliderTop(GameObject go, float top)
    {
        float delta = top - ColliderTop(go);
        Vector3 p = go.transform.position;
        go.transform.position = new Vector3(p.x, p.y + delta, p.z);
        log.Add(go.name + " top -> " + top.ToString("0.00") + " (dy " + delta.ToString("+0.00;-0.00") + ")");
    }

    static float ColliderWidth(GameObject go)
    {
        BoxCollider2D box = go.GetComponent<BoxCollider2D>();
        if (box == null) return 1f;
        return box.size.x * go.transform.localScale.x;
    }

    static SpriteRenderer EnsureVisual(GameObject go, string spritePath, float width, string layer, int order)
    {
        Transform child = go.transform.Find("Z2A_Visual");
        if (child == null)
        {
            GameObject v = new GameObject("Z2A_Visual");
            v.transform.SetParent(go.transform, false);
            child = v.transform;
        }
        SpriteRenderer sr = child.GetComponent<SpriteRenderer>();
        if (sr == null) sr = child.gameObject.AddComponent<SpriteRenderer>();

        Sprite s = LoadSprite(spritePath);
        sr.sprite = s;
        sr.sortingLayerName = layer;
        sr.sortingOrder = order;
        child.localPosition = Vector3.zero;

        if (s != null && s.bounds.size.x > 0.01f)
        {
            float k = width / s.bounds.size.x;
            child.localScale = new Vector3(k, k, 1f);
        }
        return sr;
    }

    static GameObject CreateSprite(string name, string spritePath, float x, float y, string layer, int order, float width = 0f, Transform parent = null)
    {
        GameObject go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, true);
        go.transform.position = new Vector3(x, y, 0f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        Sprite s = LoadSprite(spritePath);
        sr.sprite = s;
        sr.sortingLayerName = layer;
        sr.sortingOrder = order;

        if (width > 0f && s != null && s.bounds.size.x > 0.01f)
        {
            float k = width / s.bounds.size.x;
            go.transform.localScale = new Vector3(k, k, 1f);
        }
        return go;
    }

    static void CleanupPreviousRun()
    {
        List<GameObject> doomed = new List<GameObject>();
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (go.name.StartsWith("Z2A_") && go.transform.parent == null) doomed.Add(go);

        foreach (GameObject go in doomed)
            Object.DestroyImmediate(go);
        log.Add("cleanup: удалено прошлых объектов " + doomed.Count);
    }

    // ---------- 1. вода ----------

    static void BuildWaterPlane()
    {
        GameObject body = FindObj("Z2_WaterBody");
        GameObject surface = FindObj("Z2_WaterSurface");
        if (body != null) { body.SetActive(false); log.Add("Z2_WaterBody (растянутый WaterDeep, scale.x=" + body.transform.localScale.x.ToString("0") + ") -> SetActive(false)"); }
        if (surface != null) { surface.SetActive(false); log.Add("Z2_WaterSurface (LakeWater полоса) -> SetActive(false)"); }

        GameObject root = new GameObject("Z2A_WaterPlane");
        root.transform.position = Vector3.zero;

        const float waterTop = -0.2f;
        const float seabedTop = -3.55f;

        // дно
        Sprite seabed = LoadSprite("Assets/Art/Level01/WaterSlices/Seabed_01.png");
        float seabedW = seabed != null ? seabed.bounds.size.x : 7.06f;
        int nSeabed = 0;
        for (float x = 202f; x < 391f; x += seabedW * 0.98f)
        {
            CreateSprite("Z2A_Seabed", "Assets/Art/Level01/WaterSlices/Seabed_01.png", x, seabedTop - 3.2f, "Mid", -20, 0f, root.transform);
            nSeabed++;
        }

        // тело воды: Water_Block (3.62 x 3.72) — один ряд по глубине
        Sprite block = LoadSprite("Assets/Art/Level01/ModularSlices/Water_Block.png");
        float bw = block != null ? block.bounds.size.x : 3.62f;
        float bh = block != null ? block.bounds.size.y : 3.72f;
        float bodyCenterY = waterTop - bh * 0.5f + 0.15f;
        int nBody = 0;
        for (float x = 202f; x < 391f; x += bw * 0.97f)
        {
            CreateSprite("Z2A_WaterBody", "Assets/Art/Level01/ModularSlices/Water_Block.png", x, bodyCenterY, "Mid", -19, 0f, root.transform);
            nBody++;
        }

        // поверхность: LakeWater (17.74 x 2.87) — тонкая полоса бликов
        Sprite lake = LoadSprite("Assets/Art/Level01/ModularSlices/LakeWater.png");
        float lw = lake != null ? lake.bounds.size.x : 17.74f;
        int nSurf = 0;
        for (float x = 202f + lw * 0.5f; x < 391f; x += lw * 0.96f)
        {
            GameObject s = CreateSprite("Z2A_WaterSurface", "Assets/Art/Level01/ModularSlices/LakeWater.png", x, waterTop - 0.28f, "Mid", -18, 0f, root.transform);
            s.transform.localScale = new Vector3(s.transform.localScale.x, 0.42f, 1f);
            nSurf++;
        }

        log.Add("вода: дно " + nSeabed + " x Seabed_01, тело " + nBody + " x Water_Block (top " + waterTop + "), поверхность " + nSurf + " x LakeWater; диапазон 202…390");
    }

    // ---------- 2. платформы зоны II ----------

    static void RaiseZone2Platforms()
    {
        // 07 мелководье: камни-ступени -> top 1.0
        string[] stones07 = { "ShoreStone", "Stone_A", "StepStone_1", "Stone_B", "Stone_C", "StepStone_2" };
        string[] stoneSprites = {
            "Assets/Art/Level01/WaterSlices/Stone_10.png",
            "Assets/Art/Level01/WaterSlices/Stone_13.png",
            "Assets/Art/Level01/ModularSlices/SteppingStone_03.png",
            "Assets/Art/Level01/WaterSlices/Stone_15.png",
            "Assets/Art/Level01/WaterSlices/Stone_16.png",
            "Assets/Art/Level01/WaterSlices/Stone_18.png"
        };
        for (int i = 0; i < stones07.Length; i++)
        {
            GameObject go = FindObj(stones07[i]);
            if (go == null) { log.Add("НЕ НАЙДЕН " + stones07[i]); continue; }
            SetColliderTop(go, 1.0f);
            EnsureVisual(go, stoneSprites[i], Mathf.Max(1.6f, ColliderWidth(go)), "Ground", 10);
        }

        // 08 острова: 2.0 / 3.0 / 4.5
        SetIsland("Island_2", 2.0f, "Assets/Art/Level01/WaterSlices/Stone_24.png");
        SetIsland("Island_3", 3.0f, "Assets/Art/Level01/WaterSlices/Stone_25.png");
        SetIsland("Island_Final", 4.5f, "Assets/Art/Level01/WaterSlices/Stone_26.png");

        // 09 переправа: доки -> top 5.0
        SetDock("Bridge_Section_01 (1)", 5.0f, "Assets/Art/Level01/ModularSlices/Bridge_Section_01.png");
        SetDock("Bridge_Section_02", 5.0f, "Assets/Art/Level01/ModularSlices/Bridge_Section_02.png");
        SetDock("Z2Fix_CrossStep", 5.0f, "Assets/Art/Level01/ModularSlices/Bridge_Section_03.png");
        SetDock("Z2Fix_CrossExit", 5.0f, "Assets/Art/Level01/ModularSlices/Bridge_Long_01.png");

        // 10 подъём водопада: 5.0 -> 8.0 (снимаем уступ 10→11)
        SetLedge("Z2Fix_FallBase", 5.0f, "Assets/Art/Level01/WaterSlices/Stone_13.png");
        SetLedge("Z2Fix_Ascend_1", 6.0f, "Assets/Art/Level01/WaterSlices/Stone_14.png");
        SetLedge("Z2Fix_Ascend_2", 7.0f, "Assets/Art/Level01/WaterSlices/Stone_15.png");
        SetLedge("Z2Fix_Ascend_3", 7.5f, "Assets/Art/Level01/WaterSlices/Stone_16.png");
        SetLedge("Z2Fix_FallTop", 8.0f, "Assets/Art/Level01/ModularSlices/Platform_Wide_A.png");
    }

    static void SetIsland(string name, float top, string spritePath)
    {
        GameObject go = FindObj(name);
        if (go == null) { log.Add("НЕ НАЙДЕН " + name); return; }
        SetColliderTop(go, top);
        EnsureVisual(go, spritePath, Mathf.Max(3.2f, ColliderWidth(go)), "Ground", 9);
    }

    static void SetDock(string name, float top, string spritePath)
    {
        GameObject go = FindObj(name);
        if (go == null) { log.Add("НЕ НАЙДЕН " + name); return; }
        SetColliderTop(go, top);
        EnsureVisual(go, spritePath, Mathf.Max(3.0f, ColliderWidth(go)), "Props", 100);
    }

    static void SetLedge(string name, float top, string spritePath)
    {
        GameObject go = FindObj(name);
        if (go == null) { log.Add("НЕ НАЙДЕН " + name); return; }
        SetColliderTop(go, top);
        EnsureVisual(go, spritePath, Mathf.Max(2.6f, ColliderWidth(go)), "Ground", 11);
    }

    // ---------- 3. водопад комнаты 10 ----------

    static void BuildWaterfallRoom10()
    {
        GameObject root = new GameObject("Z2A_Waterfall_R10");
        root.transform.position = Vector3.zero;

        // основная струя: Waterfall_A 4.15 x 8.05 -> top 8.6, низ ~ -0.5
        CreateSprite("Z2A_WaterfallMain", "Assets/Art/Level01/ModularSlices/Waterfall_A.png", 371f, 4.4f, "Mid", -12, 8.3f, root.transform);

        // каскады: три уровня пены по высоте
        string[] cascades = {
            "Assets/Art/Level01/WaterSlices/Cascade_1_01.png",
            "Assets/Art/Level01/WaterSlices/Cascade_2_01.png",
            "Assets/Art/Level01/WaterSlices/Cascade_3_01.png"
        };
        float[] cascadeY = { 2.2f, 4.6f, 7.0f };
        for (int i = 0; i < cascades.Length; i++)
            CreateSprite("Z2A_Cascade" + (i + 1), cascades[i], 371f, cascadeY[i], "FX", 1, 5.0f, root.transform);

        // туман у подножия
        CreateSprite("Z2A_Mist", "Assets/Art/Level01/WaterSlices/Mist_01.png", 371f, -0.3f, "FX", 2, 6.0f, root.transform);
        CreateSprite("Z2A_Mist2", "Assets/Art/Level01/WaterSlices/Mist_14.png", 373.5f, 0.2f, "FX", 2, 4.0f, root.transform);

        // брызги у основания
        CreateSprite("Z2A_Splash", "Assets/Art/Level01/WaterSlices/SplashHit_05.png", 369f, 0.0f, "FX", 3, 2.4f, root.transform);

        log.Add("комната 10: водопад Waterfall_A top 8.6 + 3 каскада + туман/брызги (x=371, Mid/-12)");
    }

    // ---------- 4. водопад комнаты 05 ----------

    static void ShrinkWaterfallRoom05()
    {
        GameObject wf = FindObj("Z2_Waterfall");
        if (wf != null)
        {
            SpriteRenderer sr = wf.GetComponent<SpriteRenderer>();
            if (sr != null) sr.sortingLayerName = "Mid";
            if (sr != null) sr.sortingOrder = -12;
            wf.transform.position = new Vector3(181f, 1.4f, 0f);
            wf.transform.localScale = new Vector3(1.1f, 1.15f, 1f);
            log.Add("комната 05: Z2_Waterfall scale 6.17x5.32 -> 1.10x1.15, поз (181, 1.4), Mid/-12 (за мостом)");
        }
        else log.Add("НЕ НАЙДЕН Z2_Waterfall");

        GameObject c1 = FindObj("Z2C_Cascade_1");
        GameObject c2 = FindObj("Z2C_Cascade_2");
        GameObject c3 = FindObj("Z2C_Cascade_3");
        ShrinkTo(c1, new Vector2(1.3f, 1.3f), new Vector3(176.5f, 1.0f, 0f), "каскад 1");
        ShrinkTo(c2, new Vector2(1.1f, 1.1f), new Vector3(184.5f, 0.6f, 0f), "каскад 2");
        ShrinkTo(c3, new Vector2(1.0f, 1.0f), new Vector3(186.5f, 2.0f, 0f), "каскад 3");

        GameObject mist = FindObj("Z2W_Mist");
        ShrinkTo(mist, new Vector2(2.0f, 0.9f), new Vector3(181f, -2.6f, 0f), "туман");
    }

    static void ShrinkTo(GameObject go, Vector2 scale, Vector3 pos, string what)
    {
        if (go == null) { log.Add("НЕ НАЙДЕН " + what); return; }
        go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
        go.transform.position = pos;
        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        if (sr != null) { sr.sortingLayerName = "Mid"; sr.sortingOrder = -13; }
        log.Add("комната 05 " + what + ": scale -> " + scale.x + "x" + scale.y);
    }

    // ---------- 5. щука ----------

    static void DisablePike()
    {
        GameObject pike = FindObj("Pike_CrossingGap");
        if (pike == null) { log.Add("НЕ НАЙДЕНPike_CrossingGap"); return; }
        pike.SetActive(false);
        log.Add("Pike_CrossingGap -> SetActive(false) (файл не удалён)");
    }

    // ---------- 6. чекпоинт «Переправа» ----------

    static void RemoveCrossingCheckpoint()
    {
        GameObject cp = FindObj("Checkpoint_Переправа");
        if (cp == null) { log.Add("НЕ НАЙДЕН Checkpoint_Переправа"); return; }
        Object.DestroyImmediate(cp);
        log.Add("Checkpoint_Переправа (x=354) удалён из сцены");
    }

    // ---------- 7. противники 01–03 и 08 ----------

    static void AddEnemiesFirstRooms()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Hyena.prefab");
        if (prefab == null) { log.Add("НЕ НАЙДЕН Hyena.prefab"); return; }

        GameObject level = FindObj("LevelFlow");
        LevelFlowController flow = level != null ? level.GetComponent<LevelFlowController>() : null;

        SpawnRoom("Z2A_Hyena_R01", prefab, new Vector2(38f, 0f), "Room_01", "Assets/Level/Rooms/Zone1/Room_01.asset", flow, new Vector2(38f, 2f), new Vector2(16f, 10f), "Лагерь: подход к тропе");
        SpawnRoom("Z2A_Hyena_R02", prefab, new Vector2(60f, 0f), "Room_02", "Assets/Level/Rooms/Zone1/Room_02.asset", flow, new Vector2(66f, 2f), new Vector2(34f, 10f), "Выход из лагеря");
        SpawnRoom("Z2A_Hyena_R02b", prefab, new Vector2(76f, 0f), "Room_02", "Assets/Level/Rooms/Zone1/Room_02.asset", flow, new Vector2(66f, 2f), new Vector2(34f, 10f), "Выход из лагеря");
        SpawnRoom("Z2A_Hyena_R03", prefab, new Vector2(92f, 0f), "Room_03", "Assets/Level/Rooms/Zone1/Room_03.asset", flow, new Vector2(103f, 4f), new Vector2(38f, 12f), "Поляна: до ямы");
        SpawnRoom("Z2A_Hyena_R03b", prefab, new Vector2(117f, 1.5f), "Room_03", "Assets/Level/Rooms/Zone1/Room_03.asset", flow, new Vector2(103f, 4f), new Vector2(38f, 12f), "Поляна: уступ");
        SpawnRoom("Z2A_Hyena_R08", prefab, new Vector2(290f, 2.0f), "Room_08", "Assets/Level/Rooms/Zone2/Room_08.asset", flow, new Vector2(295f, 4f), new Vector2(40f, 14f), "Островки");
        SpawnRoom("Z2A_Hyena_R08b", prefab, new Vector2(302f, 3.0f), "Room_08", "Assets/Level/Rooms/Zone2/Room_08.asset", flow, new Vector2(295f, 4f), new Vector2(40f, 14f), "Островки");
    }

    static void SpawnRoom(string name, GameObject prefab, Vector2 pos, string roomAssetName, string roomAssetPath,
                          LevelFlowController flow, Vector2 boxCenter, Vector2 boxSize, string encounterName)
    {
        GameObject enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        enemy.name = name;
        enemy.transform.position = new Vector3(pos.x, pos.y, 0f);

        GameObject holder = new GameObject(name + "_Encounter");
        holder.transform.position = new Vector3(boxCenter.x, boxCenter.y, 0f);

        BoxCollider2D box = holder.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = boxSize;
        box.offset = Vector2.zero;

        RoomDefinition room = AssetDatabase.LoadAssetAtPath<RoomDefinition>(roomAssetPath);
        EncounterController enc = holder.AddComponent<EncounterController>();
        SerializedObject so = new SerializedObject(enc);
        so.FindProperty("level").objectReferenceValue = flow;
        so.FindProperty("room").objectReferenceValue = room;
        SerializedProperty enemies = so.FindProperty("enemies");
        enemies.arraySize = 1;
        enemies.GetArrayElementAtIndex(0).objectReferenceValue = enemy;
        so.FindProperty("gates").arraySize = 0;
        so.FindProperty("encounterName").stringValue = encounterName;
        so.FindProperty("activateOnStart").boolValue = true;
        so.FindProperty("activateByBounds").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();

        log.Add("противник " + name + " @(" + pos.x + "," + pos.y + ") + EncounterController «" + encounterName + "» (room=" + roomAssetName + ")");
    }

    // ---------- 8. передний план ----------

    static void ApplyForegroundLayer()
    {
        GameObject fg = FindObj("Foreground");
        if (fg == null) { log.Add("НЕ НАЙДЕН Foreground"); return; }
        SpriteRenderer sr = fg.GetComponent<SpriteRenderer>();
        if (sr == null) { log.Add("Foreground без SpriteRenderer"); return; }
        sr.sortingLayerName = "Foreground";
        sr.sortingOrder = 0;
        log.Add("Foreground -> Sorting Layer Foreground/0");
    }
}
