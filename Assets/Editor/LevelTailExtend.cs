using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Удлиняет комнату 18 до x=748 по инфографике: земля, стена, финиш, границы комнаты и камеры.
/// Идемпотентно.
/// </summary>
public static class LevelTailExtend
{
    private const string ScenePath = "Assets/Scenes/Level01_Full.unity";
    private const float NewEnd = 748f;
    private const float FinishX = 738f;

    [MenuItem("Tools/Хомяк/Уровень: удлинить комнату 18 до 748")]
    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 1. Земля комнаты 18: добираем полосу до 748.
        GameObject old = GameObject.Find("Z2Fix_TailGround");
        if (old != null) Object.DestroyImmediate(old);

        Transform room18 = GameObject.Find("Rooms").transform.Find("Room_18_Finish");
        if (room18 == null)
        {
            Debug.LogError("[TailExtend] нет Room_18_Finish");
            return;
        }

        GameObject ground = new GameObject("Z2Fix_TailGround");
        ground.transform.SetParent(room18, false);
        ground.transform.position = new Vector3((696f + NewEnd) * 0.5f, -0.5f, 0f);
        BoxCollider2D box = ground.AddComponent<BoxCollider2D>();
        box.size = new Vector2(NewEnd - 696f, 1f);

        Sprite grass = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Level01/ModularSlices/GroundTile_Long.png");
        if (grass != null)
        {
            GameObject top = new GameObject("Top");
            top.transform.SetParent(ground.transform, false);
            top.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            SpriteRenderer r = top.AddComponent<SpriteRenderer>();
            r.sprite = grass;
            r.sortingLayerName = "Ground";
            r.sortingOrder = 11;
            top.transform.localScale = new Vector3((NewEnd - 696f) / grass.bounds.size.x, 0.7f / grass.bounds.size.y, 1f);
        }

        Sprite fill = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Level01/ModularSlices/GroundFill_Tile.png");
        if (fill != null)
        {
            GameObject body = new GameObject("Fill");
            body.transform.SetParent(ground.transform, false);
            body.transform.localPosition = new Vector3(0f, -1.6f, 0f);
            SpriteRenderer r = body.AddComponent<SpriteRenderer>();
            r.sprite = fill;
            r.sortingLayerName = "Ground";
            r.sortingOrder = 10;
            body.transform.localScale = new Vector3((NewEnd - 696f) / fill.bounds.size.x, 3.2f / fill.bounds.size.y, 1f);
        }

        // 2. Стена уровня и финиш.
        GameObject wall = GameObject.Find("ZoneOneEndBoundary");
        if (wall != null) wall.transform.position = new Vector3(NewEnd + 1f, 12f, 0f);

        GameObject finish = GameObject.Find("FinishTrigger");
        if (finish == null)
        {
            Transform r18 = room18;
            foreach (Transform child in r18)
                if (child.name != null && child.name.StartsWith("FinishTrigger")) finish = child.gameObject;
        }
        if (finish != null)
        {
            finish.transform.position = new Vector3(FinishX, 6f, 0f);
            Debug.Log("[TailExtend] финиш перенесён на x=" + FinishX);
        }
        else
        {
            Debug.LogWarning("[TailExtend] FinishTrigger не найден — финиш остался на старом месте");
        }

        // 3. Данные комнаты 18 и камера.
        RoomDefinition room = AssetDatabase.LoadAssetAtPath<RoomDefinition>("Assets/Level/Rooms/Zone3/Room_18.asset");
        if (room != null)
        {
            SerializedObject so = new SerializedObject(room);
            so.FindProperty("worldMaxX").floatValue = NewEnd;
            so.FindProperty("cameraBoundsMax").vector2Value = new Vector2(NewEnd, 22f);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(room);
        }

        Debug.Log("[TailExtend] комната 18: земля до " + NewEnd + ", стена " + (NewEnd + 1f));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }
}
