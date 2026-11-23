using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Вода: мягкие материалы на гладь/глубину/водопад, пена у свай и мостков, туман у водопада.
/// Идемпотентно: объекты Z1Wat_ пересоздаются.
/// </summary>
public static class WaterFinish
{
    private const string ScenePath = "Assets/Scenes/Level01_Full.unity";

    [MenuItem("Tools/Хомяк/Вода: финиш (материалы, пена, туман)")]
    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 1. Материалы с мягким краем.
        var materialMap = new Dictionary<string, string>
        {
            { "Z2_WaterSurface", "Water_LakeSurface" },
            { "Z2_WaterBody", "Water_DeepBody" },
            { "Z2_Waterfall", "Water_FallEdge" },
            { "Z2C_Cascade_1", "Water_FallEdge" },
            { "Z2C_Cascade_2", "Water_FallEdge" },
            { "Z2C_Cascade_3", "Water_FallEdge" }
        };

        int materials = 0;
        foreach (var entry in materialMap)
        {
            GameObject go = GameObject.Find(entry.Key);
            if (go == null) continue;
            SpriteRenderer r = go.GetComponent<SpriteRenderer>();
            Material mat = FindMaterial(entry.Value);
            if (r == null || mat == null) continue;
            r.sharedMaterial = mat;
            EditorUtility.SetDirty(r);
            materials++;
        }

        // 2. Пена у свай/мостков и моих плит.
        Transform rooms = GameObject.Find("Rooms").transform;
        foreach (Transform room in rooms.Cast<Transform>().ToArray())
            foreach (Transform child in room.Cast<Transform>().ToArray())
                if (child.name.StartsWith("Z1Wat_"))
                    Object.DestroyImmediate(child.gameObject);

        GameObject foam = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/VFX_WaterFoam.prefab");
        GameObject mist = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/VFX_WaterMist.prefab");

        int foams = 0, mists = 0;
        foreach (SpriteRenderer r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (r == null) continue;
            string n = r.gameObject.name;
            bool isPier = n.StartsWith("Bridge_Patch_04") || n.StartsWith("Bridge_Section_0") ||
                          n.StartsWith("Z2Fix_Cross") || n.StartsWith("Z2Fix_Fall") || n.StartsWith("Z2Fix_Ascend");
            if (!isPier || foam == null) continue;

            Bounds b = r.bounds;
            foams += Spawn(foam, "Z1Wat_Foam", rooms, new Vector3(b.center.x, b.min.y + 0.15f, 0f), 1f);
        }

        GameObject waterfall = GameObject.Find("Z2_Waterfall");
        if (waterfall != null && mist != null)
        {
            Bounds wb = waterfall.GetComponent<SpriteRenderer>().bounds;
            mists += Spawn(mist, "Z1Wat_Mist_A", rooms, new Vector3(wb.center.x, wb.min.y + 0.8f, 0f), 1f);
            mists += Spawn(mist, "Z1Wat_Mist_B", rooms, new Vector3(wb.center.x, wb.min.y + 2.4f, 0f), 0.9f);
        }

        Debug.Log("[Water] материалов: " + materials + ", пены: " + foams + ", тумана: " + mists);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    private static int Spawn(GameObject prefab, string name, Transform roomParent, Vector3 position, float scale)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = name;
        if (roomParent != null)
            go.transform.SetParent(roomParent, true);
        go.transform.position = position;

        // Компенсируем масштаб родителя: иначе под отмасштабированным объектом
        // (например, водопадом) дочерний квад вырастает во весь экран.
        Vector3 parentScale = roomParent != null ? roomParent.lossyScale : Vector3.one;
        go.transform.localScale = new Vector3(
            scale / Mathf.Max(0.01f, Mathf.Abs(parentScale.x)),
            scale / Mathf.Max(0.01f, Mathf.Abs(parentScale.y)),
            1f);
        return 1;
    }

    private static Material FindMaterial(string name)
    {
        foreach (string guid in AssetDatabase.FindAssets(name + " t:Material"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == name)
                return AssetDatabase.LoadAssetAtPath<Material>(path);
        }
        return null;
    }
}
