using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Наполнение комнат 01–18 предметами из готовых префабов: награды-жёлуди и разрушаемые
/// бочки/ящики. Позиции берутся по фактическому полу (рейкаст), а не по surfaceY.
/// Идемпотентно: объекты Z1Pop_ пересоздаются.
/// </summary>
public static class LevelPopulate
{
    private const string ScenePath = "Assets/Scenes/Level01_Full.unity";

    [MenuItem("Tools/Хомяк/Уровень: наполнить наградами и разрушаемыми")]
    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Physics2D.SyncTransforms();

        Transform rooms = GameObject.Find("Rooms").transform;
        foreach (Transform room in rooms.Cast<Transform>().ToArray())
            foreach (Transform child in room.Cast<Transform>().ToArray())
                if (child.name.StartsWith("Z1Pop_"))
                    Object.DestroyImmediate(child.gameObject);

        GameObject acorn = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Level/Zone1/Reward_Acorn.prefab");
        GameObject barrel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Level/Zone1/BreakableBarrel.prefab");
        GameObject crate = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Level/Zone1/BreakableCrate.prefab");
        if (acorn == null || barrel == null || crate == null)
        {
            Debug.LogError("[Populate] нет одного из префабов награды/разрушаемых");
            return;
        }

        RoomDefinition[] defs = AssetDatabase.FindAssets("t:RoomDefinition")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<RoomDefinition>)
            .Where(d => d != null)
            .OrderBy(d => d.RoomId)
            .ToArray();

        int acorns = 0, breakables = 0;
        foreach (RoomDefinition def in defs)
        {
            Transform room = rooms.Cast<Transform>().FirstOrDefault(t => t.name.Contains("Room_" + def.RoomId.ToString("00")));
            if (room == null) continue;

            float[] acornXs = { def.WorldMinX + 6f, (def.WorldMinX + def.WorldMaxX) * 0.5f, def.WorldMaxX - 6f };
            foreach (float x in acornXs)
            {
                float top = FloorTopAt(x);
                if (top < -50f) continue;
                GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(acorn);
                go.name = "Z1Pop_Acorn";
                go.transform.SetParent(room, true);
                go.transform.position = new Vector3(x, top + 1.1f, 0f);
                acorns++;
            }

            // Разрушаемые — по одному на комнату, в 04/12/13/15 по два.
            float[] xs = def.RoomId == 4 || def.RoomId == 12 || def.RoomId == 13 || def.RoomId == 15
                ? new[] { def.WorldMinX + 10f, def.WorldMaxX - 10f }
                : new[] { def.WorldMinX + 10f };

            int i = 0;
            foreach (float x in xs)
            {
                float top = FloorTopAt(x);
                if (top < -50f) continue;
                GameObject prefab = (i++ % 2 == 0) ? barrel : crate;
                GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.name = "Z1Pop_Breakable";
                go.transform.SetParent(room, true);
                Collider2D col = go.GetComponent<Collider2D>();
                float y = col != null ? top - col.bounds.min.y + go.transform.position.y : top;
                go.transform.position = new Vector3(x, y, 0f);
                breakables++;
            }
        }

        Debug.Log("[Populate] наград: " + acorns + ", разрушаемых: " + breakables);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    private static float FloorTopAt(float x)
    {
        RaycastHit2D[] hits = Physics2D.RaycastAll(new Vector2(x, 12f), Vector2.down, 40f);
        float best = -1000f;
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null || hit.collider.isTrigger) continue;
            if (hit.collider.GetComponent<HyenaAI>() != null) continue;
            if (hit.collider.bounds.max.y < -12f) continue;
            if (hit.collider.bounds.max.y > best) best = hit.collider.bounds.max.y;
        }
        return best;
    }
}
