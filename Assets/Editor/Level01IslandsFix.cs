using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>T-0045: сжать разрыв Island_2→Island_3 и выровнять верх спрайтов по коллайдеру (комнаты 07–08).</summary>
public static class Level01IslandsFix
{
    const string ScenePath = "Assets/Scenes/Level01_Full.unity";
    const string Tag = "[ISL] ";
    static readonly List<string> log = new List<string>();

    [MenuItem("Hamster/Assembly/T-0045 islands fix")]
    public static void Run()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError(Tag + "сцена не открылась"); EditorApplication.Exit(2); return; }

        try
        {
            RemoveOldStones();
            AddMiddleStone();
            AlignSpriteTops();
            MeasureGaps();
        }
        catch (System.Exception e) { Debug.LogError(Tag + "ОШИБКА: " + e); EditorApplication.Exit(3); return; }

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        foreach (string s in log) Debug.Log(Tag + s);
        Debug.Log(Tag + "saved=" + saved + " actions=" + log.Count);
        EditorApplication.Exit(saved ? 0 : 4);
    }

    static GameObject FindObj(string n)
    {
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (go != null && go.name == n) return go;
        return null;
    }

    static BoxCollider2D Box(GameObject go) { return go != null ? go.GetComponent<BoxCollider2D>() : null; }

    static float Top(GameObject go)
    {
        BoxCollider2D b = Box(go);
        if (b == null) return go.transform.position.y;
        return go.transform.position.y + b.offset.y * go.transform.localScale.y + b.size.y * go.transform.localScale.y * 0.5f;
    }

    static float MinX(GameObject go) { BoxCollider2D b = Box(go); return b != null ? b.bounds.min.x : go.transform.position.x; }
    static float MaxX(GameObject go) { BoxCollider2D b = Box(go); return b != null ? b.bounds.max.x : go.transform.position.x; }

    static void RemoveOldStones()
    {
        List<GameObject> old = new List<GameObject>();
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (go != null && go.name.StartsWith("T45_Stone")) old.Add(go);
        foreach (GameObject go in old) if (go != null) Object.DestroyImmediate(go);
        log.Add("старых промежуточных камней снято: " + old.Count);
    }

    // промежуточный камень в разрыве 292.49…299.52, верх 2.5 (между 2.0 и 3.0)
    static void AddMiddleStone()
    {
        GameObject stone = new GameObject("T45_Stone_Mid");
        stone.transform.position = new Vector3(296f, 2.5f - 0.28f, 0f);   // верх = 2.5

        BoxCollider2D box = stone.AddComponent<BoxCollider2D>();
        box.size = new Vector2(2.4f, 0.56f);
        box.offset = Vector2.zero;

        GameObject vis = new GameObject("Visual");
        vis.transform.SetParent(stone.transform, false);
        SpriteRenderer sr = vis.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Level01/ModularSlices/SteppingStone_04.png");
        sr.sortingLayerName = "Ground";
        sr.sortingOrder = 10;
        if (sr.sprite != null)
        {
            float k = 2.4f / sr.sprite.bounds.size.x;
            vis.transform.localScale = new Vector3(k, k, 1f);
            // визуальный верх = верх коллайдера
            float spriteTopLocal = sr.sprite.bounds.max.y * k;
            vis.transform.localPosition = new Vector3(0f, box.size.y * 0.5f - spriteTopLocal, 0f);
        }

        GameObject shadow = new GameObject("Shadow");
        shadow.transform.SetParent(stone.transform, false);
        SpriteRenderer ssr = shadow.AddComponent<SpriteRenderer>();
        ssr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Level01/ModularSlices/Shadow_Soft.png");
        ssr.sortingLayerName = "Ground";
        ssr.sortingOrder = 9;
        ssr.color = new Color(0f, 0f, 0f, 0.4f);
        shadow.transform.localPosition = new Vector3(0f, -box.size.y * 0.5f, 0f);
        shadow.transform.localScale = new Vector3(0.9f, 0.22f, 1f);

        log.Add("T45_Stone_Mid: SteppingStone_04 + BoxCollider2D 2.4x0.56, верх 2.5, x=296 (292.5…297.2)");
    }

    // верх спрайта = верх коллайдера для островов 08 и камней 07
    static void AlignSpriteTops()
    {
        string[] names = { "Island_2", "Island_3", "Island_Final", "Stone_A", "Stone_B", "Stone_C", "StepStone_1", "StepStone_2", "ShoreStone", "T45_Stone_Mid" };
        int fixedCount = 0;
        foreach (string nm in names)
        {
            GameObject go = FindObj(nm);
            if (go == null) { log.Add("нет объекта " + nm); continue; }
            Transform vis = go.transform.Find("Z2A_Visual");
            if (vis == null) vis = go.transform.Find("Visual");
            if (vis == null) { log.Add(nm + ": нет визуального ребёнка"); continue; }

            SpriteRenderer sr = vis.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null) { log.Add(nm + ": нет спрайта"); continue; }

            float top = Top(go);
            float delta = sr.bounds.max.y - top;
            if (Mathf.Abs(delta) > 0.2f)
            {
                vis.position = new Vector3(vis.position.x, vis.position.y - delta, vis.position.z);
                fixedCount++;
                log.Add(nm + ": верх спрайта " + (sr.bounds.max.y).ToString("0.00") + " -> top " + top.ToString("0.00") + " (сдвиг " + (-delta).ToString("+0.00;-0.00") + ")");
            }
            else log.Add(nm + ": верх спрайта и top совпадают (Δ " + delta.ToString("0.00") + ")");
        }
        log.Add("выровнено объектов: " + fixedCount);
    }

    static void MeasureGaps()
    {
        string[,] pairs = { { "Island_2", "Island_3" }, { "T45_Stone_Mid", "Island_3" }, { "Island_2", "T45_Stone_Mid" }, { "Island_3", "Island_Final" } };
        for (int i = 0; i < pairs.GetLength(0); i++)
        {
            GameObject a = FindObj(pairs[i, 0]), b = FindObj(pairs[i, 1]);
            if (a == null || b == null) continue;
            float gap = MinX(b) - MaxX(a);
            log.Add("разрыв " + pairs[i, 0] + "→" + pairs[i, 1] + " = " + gap.ToString("0.00") + " unit; высоты " + Top(a).ToString("0.00") + " → " + Top(b).ToString("0.00"));
        }
    }
    /// <summary>Правка 2: свести ВСЕ визуалы объекта (не только один) к top коллайдера.</summary>
    [MenuItem("Hamster/Assembly/T-0045 islands fix 2")]
    public static void Run2()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError(Tag + "сцена не открылась"); EditorApplication.Exit(2); return; }

        string[] names = { "Island_2", "Island_3", "Island_Final", "Stone_A", "Stone_B", "Stone_C", "StepStone_1", "StepStone_2", "ShoreStone", "T45_Stone_Mid" };
        foreach (string nm in names)
        {
            GameObject go = FindObj(nm);
            if (go == null) { log.Add("нет объекта " + nm); continue; }
            BoxCollider2D box = Box(go);
            if (box == null) { log.Add(nm + ": нет коллайдера"); continue; }

            SpriteRenderer[] kids = go.GetComponentsInChildren<SpriteRenderer>(true);
            if (kids.Length == 0) { log.Add(nm + ": визуалов нет"); continue; }

            float top = Top(go);
            float groupTop = float.MinValue;
            foreach (SpriteRenderer sr in kids)
                if (sr != null && sr.sprite != null && sr.bounds.max.y > groupTop) groupTop = sr.bounds.max.y;

            float delta = groupTop - top;
            if (Mathf.Abs(delta) > 0.2f)
            {
                foreach (SpriteRenderer sr in kids)
                    if (sr != null) sr.transform.position = new Vector3(sr.transform.position.x, sr.transform.position.y - delta, sr.transform.position.z);
                log.Add(nm + ": spriteTop " + groupTop.ToString("0.00") + " -> top " + top.ToString("0.00") + " (сдвиг " + (-delta).ToString("+0.00;-0.00") + ", визуалов " + kids.Length + ")");
            }
            else log.Add(nm + ": уже совпадает — spriteTop " + groupTop.ToString("0.00") + ", top " + top.ToString("0.00") + " (Δ " + delta.ToString("0.00") + ", визуалов " + kids.Length + ")");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        foreach (string s in log) Debug.Log(Tag + s);
        Debug.Log(Tag + "saved=" + saved + " actions=" + log.Count);
        EditorApplication.Exit(saved ? 0 : 4);
    }
    /// <summary>Правка 3 (по правилу Tech Lead): спрайт на дизайнерской высоте, коллайдер двигаем под видимый верх.</summary>
    [MenuItem("Hamster/Assembly/T-0045 islands fix 3")]
    public static void Run3()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError(Tag + "сцена не открылась"); EditorApplication.Exit(2); return; }

        string[] names = { "Island_2", "Island_3", "Island_Final", "T45_Stone_Mid", "Stone_A", "Stone_B", "Stone_C", "StepStone_1", "StepStone_2", "ShoreStone" };
        float[] tops = { 2.0f, 3.0f, 4.5f, 2.5f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f };

        for (int i = 0; i < names.Length; i++)
        {
            GameObject go = FindObj(names[i]);
            if (go == null) { log.Add("нет объекта " + names[i]); continue; }
            BoxCollider2D box = Box(go);
            if (box == null) { log.Add(names[i] + ": нет коллайдера"); continue; }

            SpriteRenderer[] kids = go.GetComponentsInChildren<SpriteRenderer>(true);
            if (kids.Length == 0) { log.Add(names[i] + ": визуалов нет"); continue; }

            // 1) спрайт — на дизайнерскую высоту (сдвигаем ВСЕ визуалы одинаково)
            float groupTop = float.MinValue;
            foreach (SpriteRenderer sr in kids)
                if (sr != null && sr.sprite != null && sr.bounds.max.y > groupTop) groupTop = sr.bounds.max.y;
            float shift = tops[i] - groupTop;
            if (Mathf.Abs(shift) > 0.01f)
                foreach (SpriteRenderer sr in kids)
                    if (sr != null) sr.transform.position = new Vector3(sr.transform.position.x, sr.transform.position.y + shift, sr.transform.position.z);

            // 2) коллайдер под видимый верх: top = дизайнерская высота
            float sy = go.transform.localScale.y;
            float half = box.size.y * sy * 0.5f;
            box.offset = new Vector2(box.offset.x, (tops[i] - go.transform.position.y) / Mathf.Max(sy, 0.0001f) - box.size.y * 0.5f);

            float spriteTop = float.MinValue;
            foreach (SpriteRenderer sr in kids)
                if (sr != null && sr.sprite != null && sr.bounds.max.y > spriteTop) spriteTop = sr.bounds.max.y;

            log.Add(names[i] + ": spriteTop " + spriteTop.ToString("0.00") + " | collider.max.y " + box.bounds.max.y.ToString("0.00") + " | профиль " + tops[i].ToString("0.00") + " | Δ " + (box.bounds.max.y - spriteTop).ToString("0.000") + " | визуалов " + kids.Length);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        foreach (string s in log) Debug.Log(Tag + s);
        Debug.Log(Tag + "saved=" + saved + " actions=" + log.Count);
        EditorApplication.Exit(saved ? 0 : 4);
    }
    /// <summary>Правка 4: главный визуал (Z2A_Visual) на дизайнерской высоте, декор не выше него, коллайдер под видимый верх.</summary>
    [MenuItem("Hamster/Assembly/T-0045 islands fix 4")]
    public static void Run4()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError(Tag + "сцена не открылась"); EditorApplication.Exit(2); return; }

        string[] names = { "Island_2", "Island_3", "Island_Final", "T45_Stone_Mid", "Stone_A", "Stone_B", "Stone_C", "StepStone_1", "StepStone_2", "ShoreStone" };
        float[] tops = { 2.0f, 3.0f, 4.5f, 2.5f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f };

        for (int i = 0; i < names.Length; i++)
        {
            GameObject go = FindObj(names[i]);
            if (go == null) { log.Add("нет объекта " + names[i]); continue; }
            BoxCollider2D box = Box(go);
            if (box == null) continue;

            SpriteRenderer[] kids = go.GetComponentsInChildren<SpriteRenderer>(true);
            if (kids.Length == 0) continue;

            // главный визуал: Z2A_Visual (созданный нами), иначе самый крупный по площади
            SpriteRenderer main = null;
            foreach (SpriteRenderer sr in kids)
                if (sr != null && sr.gameObject.name == "Z2A_Visual") { main = sr; break; }
            if (main == null)
            {
                float best = -1f;
                foreach (SpriteRenderer sr in kids)
                {
                    if (sr == null || sr.sprite == null) continue;
                    float area = sr.bounds.size.x * sr.bounds.size.y;
                    if (area > best) { best = area; main = sr; }
                }
            }
            if (main == null) { log.Add(names[i] + ": главный визуал не найден"); continue; }

            // 1) главный визуал — верх на дизайнерской высоте
            float mainTop = main.bounds.max.y;
            float shift = tops[i] - mainTop;
            main.transform.position = new Vector3(main.transform.position.x, main.transform.position.y + shift, main.transform.position.z);

            // 2) декор не должен торчать выше поверхности
            int decorMoved = 0;
            foreach (SpriteRenderer sr in kids)
            {
                if (sr == null || sr == main || sr.sprite == null) continue;
                float top = sr.bounds.max.y;
                if (top > tops[i] + 0.3f)
                {
                    sr.transform.position = new Vector3(sr.transform.position.x, sr.transform.position.y - (top - tops[i] - 0.05f), sr.transform.position.z);
                    decorMoved++;
                }
            }

            // 3) коллайдер — под видимый верх главного визуала
            float sy = Mathf.Max(go.transform.localScale.y, 0.0001f);
            box.offset = new Vector2(box.offset.x, (tops[i] - go.transform.position.y) / sy - box.size.y * 0.5f);

            float maxTop = float.MinValue;
            foreach (SpriteRenderer sr in kids)
                if (sr != null && sr.sprite != null && sr.bounds.max.y > maxTop) maxTop = sr.bounds.max.y;

            log.Add(names[i] + ": main(" + main.gameObject.name + ") spriteTop " + (tops[i]).ToString("0.00") + " | collider.max.y " + box.bounds.max.y.ToString("0.00") + " | maxTop всех " + maxTop.ToString("0.00") + " | Δ " + (box.bounds.max.y - main.bounds.max.y).ToString("0.000") + " | декор сдвинут " + decorMoved);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        foreach (string s in log) Debug.Log(Tag + s);
        Debug.Log(Tag + "saved=" + saved + " actions=" + log.Count);
        EditorApplication.Exit(saved ? 0 : 4);
    }
    /// <summary>Правка 5: главный визуал = САМЫЙ КРУПНЫЙ по площади спрайт; его верх = дизайнерская высота; коллайдер под него.</summary>
    [MenuItem("Hamster/Assembly/T-0045 islands fix 5")]
    public static void Run5()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError(Tag + "сцена не открылась"); EditorApplication.Exit(2); return; }

        string[] names = { "Island_2", "Island_3", "Island_Final", "T45_Stone_Mid", "Stone_A", "Stone_B", "Stone_C", "StepStone_1", "StepStone_2", "ShoreStone" };
        float[] tops = { 2.0f, 3.0f, 4.5f, 2.5f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f };

        for (int i = 0; i < names.Length; i++)
        {
            GameObject go = FindObj(names[i]);
            if (go == null) { log.Add("нет " + names[i]); continue; }
            BoxCollider2D box = Box(go);
            if (box == null) continue;
            SpriteRenderer[] kids = go.GetComponentsInChildren<SpriteRenderer>(true);
            if (kids.Length == 0) continue;

            // главный визуал — самый крупный по площади
            SpriteRenderer main = null; float best = -1f;
            foreach (SpriteRenderer sr in kids)
            {
                if (sr == null || sr.sprite == null) continue;
                float area = sr.bounds.size.x * sr.bounds.size.y;
                if (area > best) { best = area; main = sr; }
            }
            if (main == null) continue;

            float before = main.bounds.max.y;
            float shift = tops[i] - before;
            main.transform.position = new Vector3(main.transform.position.x, main.transform.position.y + shift, main.transform.position.z);

            int pushed = 0;
            foreach (SpriteRenderer sr in kids)
            {
                if (sr == null || sr == main || sr.sprite == null) continue;
                float top = sr.bounds.max.y;
                if (top > tops[i] + 0.3f)
                {
                    sr.transform.position = new Vector3(sr.transform.position.x, sr.transform.position.y - (top - tops[i] - 0.05f), sr.transform.position.z);
                    pushed++;
                }
            }

            float sy = Mathf.Max(go.transform.localScale.y, 0.0001f);
            box.offset = new Vector2(box.offset.x, (tops[i] - go.transform.position.y) / sy - box.size.y * 0.5f);

            log.Add(names[i] + ": main площадь " + best.ToString("0.0") + ", его верх " + before.ToString("0.00") + " -> " + main.bounds.max.y.ToString("0.00") +
                    " | collider.max.y " + box.bounds.max.y.ToString("0.00") + " | Δ " + (box.bounds.max.y - main.bounds.max.y).ToString("0.000") + " | декор прижат: " + pushed);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        foreach (string s in log) Debug.Log(Tag + s);
        Debug.Log(Tag + "saved=" + saved + " actions=" + log.Count);
        EditorApplication.Exit(saved ? 0 : 4);
    }
}
