using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Связывает готовые материалы воды и ambient-эффекты со сценой уровня 01.
/// Идемпотентно: объекты с префиксом Z1Amb_ пересоздаются.
/// </summary>
public static class LevelAmbientPlacement
{
    private const string ScenePath = "Assets/Scenes/Level01_Full.unity";

    [MenuItem("Tools/Хомяк/Вода и ambient: назначить материалы и расставить эффекты")]
    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 1. Материалы воды.
        var map = new Dictionary<string, string>
        {
            { "Z2_WaterBody", "Water_DeepBody" },
            { "Z2_WaterSurface", "Water_LakeSurface" },
            { "WaterShore_Edge", "Water_FallEdge" },
            { "Z2_Waterfall", "Water_FallEdge" }
        };

        int materials = 0;
        foreach (SpriteRenderer r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (r == null) continue;
            string name = r.gameObject.name;
            string materialName = null;
            foreach (var entry in map)
                if (name.IndexOf(entry.Key, System.StringComparison.Ordinal) >= 0) { materialName = entry.Value; break; }
            if (materialName == null && name.StartsWith("Water_Patch")) materialName = "Water_PatchSoft";
            if (materialName == null && name.StartsWith("Z2C_Cascade")) materialName = "Water_FallEdge";
            if (materialName == null) continue;

            Material mat = FindMaterial(materialName);
            if (mat == null) continue;
            if (r.sharedMaterial == mat) continue;
            r.sharedMaterial = mat;
            EditorUtility.SetDirty(r);
            materials++;
        }

        // 2. Ambient по комнатам.
        Transform rooms = GameObject.Find("Rooms").transform;
        foreach (Transform room in rooms.Cast<Transform>().ToArray())
        {
            foreach (Transform child in room.Cast<Transform>().ToArray())
                if (child.name.StartsWith("Z1Amb_"))
                    Object.DestroyImmediate(child.gameObject);
        }

        int placed = 0;
        foreach (Transform room in rooms.Cast<Transform>().ToArray())
        {
            if (!room.name.StartsWith("Room_")) continue;
            Vector3 center = RoomCenter(room);
            bool water = room.name.Contains("Lake") || room.name.Contains("Shallows") ||
                         room.name.Contains("Islands") || room.name.Contains("Crossing") ||
                         room.name.Contains("Waterfall");

            placed += Spawn(room, "VFX_AmbientDust", "Z1Amb_Dust", center + new Vector3(0f, 4f, 0f), 8f);
            if (water)
                placed += Spawn(room, "VFX_WaterMist", "Z1Amb_Mist", center + new Vector3(-2f, 1.5f, 0f), 6f);
            if (room.name.Contains("Waterfall"))
            {
                placed += Spawn(room, "VFX_WaterFoam", "Z1Amb_Foam_A", new Vector3(366f, 1.2f, 0f), 3f);
                placed += Spawn(room, "VFX_WaterFoam", "Z1Amb_Foam_B", new Vector3(381f, 2.2f, 0f), 3f);
            }
        }

        // 3. Две проверки: на арене — дымка у ворот, у воды — пена.
        placed += Spawn(GameObject.Find("Rooms").transform.Find("Room_17_BossArena"), "VFX_AmbientDust", "Z1Amb_ArenaDust", new Vector3(636f, 5f, 0f), 12f);

        Debug.Log("[Ambient] материалов назначено: " + materials + ", эффектов расставлено: " + placed);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    private static int Spawn(Transform room, string prefabName, string name, Vector3 position, float size)
    {
        if (room == null) return 0;
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/" + prefabName + ".prefab");
        if (prefab == null)
        {
            Debug.LogWarning("[Ambient] нет префаба " + prefabName);
            return 0;
        }
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = name;
        go.transform.SetParent(room, true);
        go.transform.position = position;
        go.transform.localScale = Vector3.one * size;
        return 1;
    }

    private static Vector3 RoomCenter(Transform room)
    {
        RoomDefinition definition = AssetDatabase.FindAssets("t:RoomDefinition")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<RoomDefinition>)
            .FirstOrDefault(r => r != null && room.name.Contains(r.RoomId.ToString("00")));
        if (definition != null)
            return new Vector3((definition.WorldMinX + definition.WorldMaxX) * 0.5f, definition.SurfaceY, 0f);
        return room.position;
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
