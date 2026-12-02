using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Сцена-правка перед PlayMode: энкаунтеры без автостарта, спавн гиены от границы, один босс.</summary>
public static class Level01PlayModePrep
{
    const string ScenePath = "Assets/Scenes/Level01_Full.unity";
    const string Tag = "[PREP] ";
    static readonly List<string> log = new List<string>();

    [MenuItem("Hamster/Assembly/PlayMode prep")]
    public static void Run()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError(Tag + "сцена не открылась"); EditorApplication.Exit(2); return; }

        try
        {
            DisableAutoStart();
            MoveHyenaFromBoundary();
            RemoveDuplicateBoss();
        }
        catch (System.Exception e) { Debug.LogError(Tag + "ОШИБКА: " + e); EditorApplication.Exit(3); return; }

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        foreach (string s in log) Debug.Log(Tag + s);
        Debug.Log(Tag + "saved=" + saved + " actions=" + log.Count);
        EditorApplication.Exit(saved ? 0 : 4);
    }

    static void DisableAutoStart()
    {
        int n = 0;
        foreach (EncounterController enc in Object.FindObjectsByType<EncounterController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (enc == null) continue;
            SerializedObject so = new SerializedObject(enc);
            SerializedProperty byBounds = so.FindProperty("activateByBounds");
            SerializedProperty onStart = so.FindProperty("activateOnStart");
            if (byBounds == null || onStart == null) continue;
            if (!byBounds.boolValue) continue;
            if (!onStart.boolValue) continue;
            onStart.boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            n++;
        }
        log.Add("activateOnStart=0 у энкаунтеров с activateByBounds: " + n);
    }

    static void MoveHyenaFromBoundary()
    {
        // гиена комнаты 01 (x=38) кусала героя у границы 48 и отбрасывала за камеру
        GameObject hyena = null, box = null;
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (go == null) continue;
            if (go.name == "Z2A_Hyena_R01") hyena = go;
            if (go.name == "Z2A_Hyena_R01_Encounter") box = go;
        }

        if (hyena != null)
        {
            Vector3 p = hyena.transform.position;
            hyena.transform.position = new Vector3(32f, p.y, p.z);
            log.Add("Z2A_Hyena_R01: x=38 -> 32 (16 unit от границы 48, было 10)");
        }
        else log.Add("Z2A_Hyena_R01 не найден");

        if (box != null)
        {
            box.transform.position = new Vector3(32f, box.transform.position.y, 0f);
            BoxCollider2D b = box.GetComponent<BoxCollider2D>();
            if (b != null) b.size = new Vector2(14f, 10f);
            log.Add("Z2A_Hyena_R01_Encounter: коробка входа -> центр 32, ширина 14 (30…44, граница 48 не захвачена)");
        }
        else log.Add("Z2A_Hyena_R01_Encounter не найден");
    }

    static void RemoveDuplicateBoss()
    {
        GameObject dup = null;
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (go != null && go.name == "HyenaBoss_Arena") { dup = go; break; }

        if (dup == null) { log.Add("HyenaBoss_Arena не найден — дубля нет"); return; }
        Object.DestroyImmediate(dup);
        log.Add("дубль HyenaBoss_Arena (638) удалён из сцены; активный Z4A_Boss (653) оставлен");
    }
}
