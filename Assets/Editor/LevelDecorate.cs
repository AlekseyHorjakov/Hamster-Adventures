using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Наполнение уровня 01 существующим артом.
/// ВАЖНО: декор земли кладём на слой Ground (он НИЖЕ Characters), иначе герой оказывается за декором.
/// Масштаб задаётся целевой высотой в юнитах, а не единым множителем.
/// </summary>
public static class LevelDecorate
{
    private const string ScenePath = "Assets/Scenes/Level01_Full.unity";
    private const string Slices = "Assets/Art/Level01/ModularSlices";
    private const string Res = "Assets/Resources/Level01";

    [MenuItem("Tools/Хомяк/Уровень: наполнить декором 01-18 и достроить арену")]
    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Physics2D.SyncTransforms();
        Transform rooms = GameObject.Find("Rooms").transform;

        foreach (Transform room in rooms.Cast<Transform>().ToArray())
            foreach (Transform child in room.Cast<Transform>().ToArray())
                if (child.name.StartsWith("Z1Dec_"))
                    Object.DestroyImmediate(child.gameObject);

        Transform camp = rooms.Find("Room_01_Camp");
        Decorate(camp, 0f,
            ("CampTent_Beige", -24f), ("CampTent_Green", -12f), ("Campfire_Tripod_A", -6f),
            ("CampTable_Long", 2f), ("CampBench", 6f), ("CampChest_Wood", 10f),
            ("CampBanner_Paw", 16f), ("CampBarrel_Prop", 20f), ("CampBedroll_Blue", 26f),
            ("CampLogBench", 32f), ("CampCauldron", 38f), ("Tree_Oak", 44f));

        Transform exit = rooms.Find("Room_02_CampExit");
        Decorate(exit, 0f,
            ("ForestBush", 54f), ("Tree_Birch", 60f), ("CampBench", 66f), ("Tree_Autumn", 78f));

        Transform glade = rooms.Find("Room_03_ForestGlade");
        Decorate(glade, 0.8f,
            ("Tree_OldHollow", 88f), ("ForestBush", 94f), ("Tree_FloweringGreen", 100f), ("Tree_Willow", 112f));

        Transform training = rooms.Find("Room_04_TrainingGround");
        Decorate(training, 2f,
            ("Barrel_Intact", 128f), ("Crate_Intact", 134f), ("CampBanner_Paw", 142f), ("Tree_Fir", 152f));

        Transform bridge = rooms.Find("Room_05_OldBridge");
        Decorate(bridge, 2f,
            ("Bridge_Post_01", 164f), ("Barrel_Intact", 176f), ("Tree_Dead", 190f));

        Transform shore = rooms.Find("Room_06_LakeShore");
        Decorate(shore, 0.1f, ("Reed_Cattails", 206f), ("Reed_Rocks", 218f), ("Rock_River_01", 230f));

        Transform shallows = rooms.Find("Room_07_Shallows");
        Decorate(shallows, 0.6f, ("Reed_Rocks", 254f), ("Rock_River_05", 268f));

        Transform islands = rooms.Find("Room_08_Islands");
        Decorate(islands, 2.5f, ("Tree_Bonsai", 278f), ("Rock_River_07", 290f), ("Tree_Sakura", 302f));

        // Комнаты 09-10 (переправа и водопад) — только вода и плиты, наземный декор туда не ставим.

        Transform forestEntry = rooms.Find("Room_11_ForestEntry");
        Decorate(forestEntry, 6f,
            ("CampLantern_Classic", 392f), ("ForestTree_Large", 398f), ("Tree_Fir", 410f),
            ("CampBanner_Paw", 418f));

        Transform ambush = rooms.Find("Room_12_Ambush");
        Decorate(ambush, 6f,
            ("Crate_Intact", 430f), ("Barrel_Intact", 438f), ("Tree_Oak", 460f));

        Transform arena = rooms.Find("Room_13_ForestArena");
        Decorate(arena, 6f, ("ArenaFence", 468f), ("CampBanner_Paw", 478f), ("ArenaFence", 500f));

        Transform pit = rooms.Find("Room_14_Camp");
        Decorate(pit, 6f,
            ("CampTent_Green", 510f), ("Campfire_Tripod_A", 516f), ("CampChest_Red", 522f),
            ("CampTable_Round", 528f));

        Transform path = rooms.Find("Room_15_DangerPath");
        Decorate(path, 6f, ("TrapDebris", 542f), ("Tree_Dead", 572f));

        Transform gate = rooms.Find("Room_16_ArenaGate");
        Decorate(gate, 0f, ("ArenaFence", 580f), ("CampLantern_Red", 596f));

        Arena(rooms);

        Debug.Log("[Decorate] декор: слой Ground/order 9 (под персонажами), масштаб по целевой высоте, арена 17 достроена");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    private static void Decorate(Transform room, float groundY, params (string sprite, float x)[] props)
    {
        if (room == null)
        {
            Debug.LogWarning("[Decorate] нет комнаты");
            return;
        }

        foreach (var prop in props)
        {
            Sprite sprite = Load(prop.sprite);
            if (sprite == null) continue;

            GameObject go = new GameObject("Z1Dec_" + prop.sprite);
            go.transform.SetParent(room, false);
            SpriteRenderer r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            // Ground ниже Characters — герой всегда перед декором.
            r.sortingLayerName = "Ground";
            r.sortingOrder = 9;

            float targetHeight = TargetHeight(prop.sprite);
            float s = targetHeight / Mathf.Max(0.01f, sprite.bounds.size.y);
            go.transform.localScale = Vector3.one * s;

            float y = groundY - r.bounds.min.y;
            go.transform.position = new Vector3(prop.x, y, 0f);
        }
    }

    private static float TargetHeight(string name)
    {
        if (name.StartsWith("Tree_") || name.Contains("ForestTree")) return 7f;
        if (name.Contains("Tent")) return 4.5f;
        if (name.Contains("Bush")) return 1.8f;
        if (name.Contains("Reed") || name.Contains("Rock_River") || name.Contains("TrapDebris")) return 1.6f;
        if (name.Contains("Fence")) return 3.2f;
        if (name.Contains("Banner")) return 3f;
        if (name.Contains("Lantern")) return 2.2f;
        if (name.Contains("Bridge_Post")) return 2.4f;
        if (name.Contains("Table") || name.Contains("Bench") || name.Contains("Cauldron") || name.Contains("Chest")) return 1.8f;
        return 1.6f;
    }

    private static void Arena(Transform rooms)
    {
        Transform room = rooms.Find("Room_17_BossArena");
        if (room == null) return;

        Block(room, "Z1Dec_Podium", 632f, 646f, 0.6f, "Platform_Wide_A");
        Block(room, "Z1Dec_PlatformL", 614f, 624f, 3.2f, "Platform_Medium_A");
        Block(room, "Z1Dec_PlatformR", 650f, 660f, 3.2f, "Platform_Medium_B");

        float[] xs = { 622f, 630f, 644f, 652f };
        int index = 1;
        foreach (float x in xs)
        {
            GameObject pillar = new GameObject("Z1Dec_Pillar_" + index++);
            pillar.transform.SetParent(room, false);
            pillar.transform.position = new Vector3(x, 2.2f, 0f);

            Sprite sprite = Load("ArenaFence");
            if (sprite == null) continue;
            SpriteRenderer r = pillar.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingLayerName = "Ground";
            r.sortingOrder = 10;
            float s = 4.4f / Mathf.Max(0.01f, sprite.bounds.size.y);
            pillar.transform.localScale = Vector3.one * s;

            BoxCollider2D box = pillar.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.8f, 4.4f);
            BreakableProp breakable = pillar.AddComponent<BreakableProp>();
            SerializedObject so = new SerializedObject(breakable);
            SerializedProperty hp = so.FindProperty("hitsToBreak");
            if (hp != null) hp.intValue = 3;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        AddProp(room, "Z1Dec_BannerL", "CampBanner_Paw", 618f, 0f);
        AddProp(room, "Z1Dec_BannerR", "CampBanner_Paw", 654f, 0f);
    }

    private static void Block(Transform room, string name, float left, float right, float top, string spriteName)
    {
        Sprite sprite = Load(spriteName);
        if (sprite == null) return;

        GameObject go = new GameObject(name);
        go.transform.SetParent(room, false);
        go.transform.position = new Vector3((left + right) * 0.5f, top - 0.4f, 0f);

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(right - left, 0.8f);

        SpriteRenderer r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingLayerName = "Ground";
        r.sortingOrder = 12;
        go.transform.localScale = new Vector3((right - left) / Mathf.Max(0.01f, sprite.bounds.size.x), 1f, 1f);
    }

    private static void AddProp(Transform room, string name, string spriteName, float x, float groundY)
    {
        Sprite sprite = Load(spriteName);
        if (sprite == null) return;
        GameObject go = new GameObject(name);
        go.transform.SetParent(room, false);
        SpriteRenderer r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingLayerName = "Ground";
        r.sortingOrder = 10;
        float s = 3f / Mathf.Max(0.01f, sprite.bounds.size.y);
        go.transform.localScale = Vector3.one * s;
        go.transform.position = new Vector3(x, groundY - r.bounds.min.y, 0f);
    }

    private static Sprite Load(string name)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Slices + "/" + name + ".png");
        if (sprite != null) return sprite;
        return AssetDatabase.LoadAssetAtPath<Sprite>(Res + "/" + name + ".png");
    }
}
