using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Ставит RunStatsOverlay на объект LevelFlow (счёт монет/убийств на финише).</summary>
public static class LevelStatsSetup
{
    [MenuItem("Tools/Хомяк/Фиксы: оверлей статистики на LevelFlow")]
    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Level01_Full.unity", OpenSceneMode.Single);
        LevelFlowController level = Object.FindFirstObjectByType<LevelFlowController>();
        if (level == null)
        {
            Debug.LogError("[Stats] нет LevelFlowController");
            return;
        }

        RunStatsOverlay overlay = level.GetComponent<RunStatsOverlay>();
        if (overlay == null)
            overlay = level.gameObject.AddComponent<RunStatsOverlay>();
        EditorUtility.SetDirty(overlay);

        Debug.Log("[Stats] RunStatsOverlay добавлен на " + level.gameObject.name);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }
}
