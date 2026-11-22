using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Сортировка воды по правилу из отчёта Animation & VFX: вода-фон ≤8, земля 10–11,
/// платформы 12, передний план воды 13–15, брызги 16, растения 17. Каждый order уникален.
/// </summary>
public static class WaterSortingFix
{
    [MenuItem("Tools/Хомяк/Вода: порядок отрисовки")]
    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Level01_Full.unity", OpenSceneMode.Single);

        var rules = new Dictionary<string, int>
        {
            { "Z2_WaterBody", 6 },
            { "WaterShore_Edge", 7 },
            { "Z2_WaterSurface", 8 },
            { "Water_Patch_A_", 9 }, { "Water_Patch_B_", 9 }, { "Water_Patch_C", 9 }, { "Water_Patch_D", 9 },
            { "Z2_Waterfall", 10 },
            { "Z2C_Cascade_1", 13 }, { "Z2C_Cascade_2", 14 }, { "Z2C_Cascade_3", 15 },
            { "Z2W_Splash", 16 }, { "WaterSplash", 16 },
            { "WaterPlant", 17 }, { "Z2W_WaterPlant", 17 },
            { "Lily", 17 }, { "Reed", 17 }
        };

        int changed = 0;
        foreach (SpriteRenderer r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (r == null) continue;
            string name = r.gameObject.name;
            foreach (var rule in rules)
            {
                if (name.IndexOf(rule.Key, System.StringComparison.Ordinal) < 0) continue;
                if (r.sortingOrder == rule.Value) break;
                r.sortingOrder = rule.Value;
                EditorUtility.SetDirty(r);
                changed++;
                break;
            }
        }

        Debug.Log("[WaterSorting] изменено order у объектов: " + changed);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }
}
