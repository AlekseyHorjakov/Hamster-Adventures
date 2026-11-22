using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Наполнение уровня 01 существующим артом: декор по комнатам 01–18, арена 17 (платформы,
/// помост, столбы), хвост комнаты 18 до x=748. Строго из ассетов проекта, без новых спрайтов.
/// Идемпотентно: объекты с префиксом Z1Dec_ пересоздаются.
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
        Transform rooms = GameObject.Find("Rooms").transform;

        foreach (Transform room in rooms.Cast<Transform>().ToArray())
        {
            foreach (Transform child in room.Cast<Transform>().ToArray())
                if (child.name.StartsWith("Z1Dec_"))
                    Object.DestroyImmediate(child.gameObject);
        }

        // ---------- Зона I: лагерь и лес (01-05) ----------
        Decorate(rooms, "Room_01_Camp", 1.2f, 0f,
            ("CampTent_Beige", -24f), ("CampTent_Green", -12f), ("Campfire_Tripod_A", -6f),
            ("CampTable_Long", 2f), ("CampBench", 6f), ("CampChest_Wood", 10f),
            ("CampBanner_Paw", 16f), ("CampBarrel_Prop", 20f), ("CampBedroll_Blue", 26f),
            ("CampLogBench", 32f), ("CampCauldron", 38f), ("Tree_Oak", 44f));

        Decorate(rooms, "Room_02_CampExit", 1.1f, 0f,
            ("ForestBush", 54f), ("Tree_Birch", 60f), ("CampBench", 66f), ("ForestBush_Fixed", 72f),
            ("Tree_Autumn", 78f));

        Decorate(rooms, "Room_03_ForestGlade", 1.1f, 0.8f,
            ("Tree_OldHollow", 88f), ("ForestBush", 94f), ("Tree_FloweringGreen", 100f),
            ("Prop_Mushroom_13,4", 106f), ("Tree_Willow", 112f), ("ForestBush_Fixed", 118f));

        Decorate(rooms, "Room_04_TrainingGround", 1.1f, 2f,
            ("Barrel_Intact", 128f), ("Crate_Intact", 134f), ("CampBanner_Paw", 142f),
            ("Barrel_Cracked", 150f), ("Crate_Cracked", 156f));

        Decorate(rooms, "Room_05_OldBridge", 1.1f, 2f,
            ("Bridge_Post_01", 164f), ("Bridge_Rope_01", 170f), ("Barrel_Intact", 176f),
            ("Bridge_Post_02", 182f), ("Tree_Dead", 190f), ("Bridge_Rope_02", 196f));

        // ---------- Зона II: озеро (06-10) ----------
        Decorate(rooms, "Room_06_LakeShore", 1.1f, 0.1f,
            ("Reed_Cattails", 206f), ("Rock_River_01", 212f), ("Reed_Rocks", 218f),
            ("Bridge_Post_03", 224f), ("Rock_River_03", 230f), ("Reed_Cattails", 234f));

        Decorate(rooms, "Room_07_Shallows", 1.1f, 0.6f,
            ("SteppingStone_02", 242f), ("SteppingStone_05", 248f), ("Reed_Rocks", 254f),
            ("SteppingStone_07", 260f), ("Rock_River_05", 268f));

        Decorate(rooms, "Room_08_Islands", 1.1f, 2.5f,
            ("Tree_Bonsai", 278f), ("SteppingStone_03", 284f), ("Rock_River_07", 290f),
            ("Tree_Sakura", 296f), ("SteppingStone_06", 302f), ("Rock_River_09", 308f));

        Decorate(rooms, "Room_09_Crossing", 1.1f, 4f,
            ("Bridge_Section_01", 318f), ("Bridge_Post_01", 324f), ("Rock_River_11", 330f),
            ("Bridge_Section_03", 336f), ("Bridge_Post_02", 342f));

        Decorate(rooms, "Room_10_Waterfall", 1.1f, 4.8f,
            ("Cliff_Chunk_A", 360f), ("WaterPlant_04_283", 366f), ("Cliff_Chunk_B", 372f),
            ("WaterPlant_08_291", 376f), ("Cliff_Small_A", 378f));

        // ---------- Зона III: лес (11-16) ----------
        Decorate(rooms, "Room_11_ForestEntry", 1.1f, 6f,
            ("CampLantern_Classic", 392f), ("ForestTree_Large", 398f), ("ForestBush", 404f),
            ("Tree_Fir", 410f), ("CampBanner_Paw", 418f), ("ForestBush_Fixed", 423f));

        Decorate(rooms, "Room_12_Ambush", 1.1f, 6f,
            ("Crate_Intact", 430f), ("Barrel_Intact", 438f), ("ForestBush", 446f),
            ("Crate_Cracked", 454f), ("Tree_Oak", 460f));

        Decorate(rooms, "Room_13_ForestArena", 1.1f, 6f,
            ("ArenaFence", 468f), ("CampBanner_Paw", 478f), ("ForestBush", 488f),
            ("ArenaFence", 500f));

        Decorate(rooms, "Room_14_Camp", 1.1f, 6f,
            ("CampTent_Green", 510f), ("Campfire_Tripod_A", 516f), ("CampChest_Red", 522f),
            ("CampTable_Round", 528f), ("CampBedroll_Green", 533f));

        Decorate(rooms, "Room_15_DangerPath", 1.1f, 6f,
            ("TrapDebris", 542f), ("Cliff_Small_B", 556f), ("TrapDebris", 566f),
            ("Tree_Dead", 572f));

        Decorate(rooms, "Room_16_ArenaGate", 1.1f, 0f,
            ("ArenaFence", 580f), ("CampLantern_Red", 596f), ("ArenaFence", 606f));

        // ---------- Зона IV: арена и выход (17-18) ----------
        Arena(rooms);

        Debug.Log("[Decorate] декор расставлен, арена 17 достроена");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    private static void Decorate(Transform rooms, string roomName, float scale, float groundY,
        params (string sprite, float x)[] props)
    {
        Transform room = rooms.Find(roomName);
        if (room == null)
        {
            Debug.LogWarning("[Decorate] нет комнаты " + roomName);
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
            r.sortingLayerName = "Props";
            r.sortingOrder = 5;
            go.transform.localScale = Vector3.one * scale;
            float lift = groundY - r.bounds.min.y;
            go.transform.position = new Vector3(prop.x, groundY + lift, 0f);
        }
    }

    /// <summary>Арена 17 по GAME_DESIGN: боковые платформы, центральный помост, 4 разрушаемых столба.</summary>
    private static void Arena(Transform rooms)
    {
        Transform room = rooms.Find("Room_17_BossArena");
        if (room == null) return;

        // Помост в центре (декор + площадка).
        Block(room, "Z1Dec_Podium", 632f, 646f, 0.6f, "Platform_Wide_A");

        // Две боковые платформы.
        Block(room, "Z1Dec_PlatformL", 614f, 624f, 3.2f, "Platform_Medium_A");
        Block(room, "Z1Dec_PlatformR", 650f, 660f, 3.2f, "Platform_Medium_B");

        // Четыре столба-укрытия: визуал + разрушаемость.
        float[] xs = { 622f, 630f, 644f, 652f };
        int index = 1;
        foreach (float x in xs)
        {
            GameObject pillar = new GameObject("Z1Dec_Pillar_" + index++);
            pillar.transform.SetParent(room, false);
            pillar.transform.position = new Vector3(x, 0f, 0f);

            Sprite sprite = Load("ArenaFence");
            if (sprite == null) continue;
            SpriteRenderer r = pillar.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingLayerName = "Props";
            r.sortingOrder = 6;
            pillar.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
            pillar.transform.position = new Vector3(x, 0f + 2.2f, 0f);

            BoxCollider2D box = pillar.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.7f, 2.2f);
            BreakableProp breakable = pillar.AddComponent<BreakableProp>();
            SerializedObject so = new SerializedObject(breakable);
            SerializedProperty hp = so.FindProperty("hitsToBreak");
            if (hp != null) hp.intValue = 3;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Ограда и стяги по краям арены.
        AddProp(room, "Z1Dec_ArenaFenceL", "ArenaFence", 612f, 0f, 0.9f);
        AddProp(room, "Z1Dec_ArenaFenceR", "ArenaFence", 660f, 0f, 0.9f);
        AddProp(room, "Z1Dec_BannerL", "CampBanner_Paw", 618f, 0f, 1f);
        AddProp(room, "Z1Dec_BannerR", "CampBanner_Paw", 654f, 0f, 1f);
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

    private static void AddProp(Transform room, string name, string spriteName, float x, float groundY, float scale)
    {
        Sprite sprite = Load(spriteName);
        if (sprite == null) return;
        GameObject go = new GameObject(name);
        go.transform.SetParent(room, false);
        SpriteRenderer r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingLayerName = "Props";
        r.sortingOrder = 6;
        go.transform.localScale = Vector3.one * scale;
        go.transform.position = new Vector3(x, groundY + (r.bounds.size.y * 0.5f), 0f);
    }

    private static Sprite Load(string name)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Slices + "/" + name + ".png");
        if (sprite != null) return sprite;
        return AssetDatabase.LoadAssetAtPath<Sprite>(Res + "/" + name + ".png");
    }
}
