using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Откат неудачной расстановки ambient-эффектов и материалов воды:
/// квады пены/дымки и частицы встали гигантскими плашками и перекрыли кадр.
/// Возвращает воде стандартный sprite-материал, удаляет Z1Amb_*.
/// </summary>
public static class LevelAmbientRollback
{
    [MenuItem("Tools/Хомяк/Вода и ambient: откатить эффекты и материалы")]
    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Level01_Full.unity", OpenSceneMode.Single);

        int removed = 0;
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t == null) continue;
            if (!t.name.StartsWith("Z1Amb_")) continue;
            Object.DestroyImmediate(t.gameObject);
            removed++;
        }

        Material spritesDefault = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        int reverted = 0;
        foreach (SpriteRenderer r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (r == null || r.sharedMaterial == null) continue;
            if (!r.sharedMaterial.name.StartsWith("Water_")) continue;
            r.sharedMaterial = spritesDefault;
            EditorUtility.SetDirty(r);
            reverted++;
        }

        Debug.Log("[AmbientRollback] удалено эффектов: " + removed + ", воде вернули стандартный материал: " + reverted);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }
}
