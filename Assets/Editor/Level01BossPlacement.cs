using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>T-0038: поставить HyenaBoss.prefab на арену 17 и связать с Encounter_Босс.</summary>
public static class Level01BossPlacement
{
    const string ScenePath = "Assets/Scenes/Level01_Full.unity";
    const string Tag = "[BOSS] ";
    static readonly List<string> log = new List<string>();

    [MenuItem("Hamster/Assembly/T-0038 place boss")]
    public static void Run()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError(Tag + "сцена не открылась"); EditorApplication.Exit(2); return; }

        try
        {
            // чистим прошлые экземпляры
            List<GameObject> old = new List<GameObject>();
            foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (go != null && (go.name == "Z4A_Boss" || go.name == "HyenaBoss" || go.name.StartsWith("HyenaBoss ("))) old.Add(go);
            foreach (GameObject go in old) if (go != null) Object.DestroyImmediate(go);

            GameObject spawn = null;
            foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (go != null && go.name == "Z3_BossSpawn") { spawn = go; break; }
            Vector3 pos = spawn != null ? new Vector3(spawn.transform.position.x, spawn.transform.position.y, 0f) : new Vector3(653f, 0f, 0f);

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/HyenaBoss.prefab");
            if (prefab == null) { log.Add("НЕ НАЙДЕН Assets/Prefabs/HyenaBoss.prefab"); Debug.Log(Tag + "нет префаба"); EditorApplication.Exit(5); return; }

            GameObject boss = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            boss.name = "Z4A_Boss";
            boss.transform.position = pos;
            boss.transform.localScale = Vector3.one;
            boss.SetActive(true);

            int visuals = 0;
            foreach (SpriteRenderer sr in boss.GetComponentsInChildren<SpriteRenderer>(true))
            {
                sr.sortingLayerName = "Characters";
                if (sr.sortingOrder < 10) sr.sortingOrder = 10;
                visuals++;
            }
            log.Add("Z4A_Boss: префаб HyenaBoss поставлен на Z3_BossSpawn (" + pos.x + ", " + pos.y + "), scale 1, SpriteRenderer на Characters: " + visuals);

            // связываем с существующим Encounter_Босс (enemies пустой — заполняем боссом)
            GameObject enc = null;
            foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (go != null && go.GetComponent<EncounterController>() != null &&
                    (go.name.StartsWith("Encounter_") && (go.name.Contains("Босс") || go.name.Contains("\\u0411")))) { enc = go; break; }

            if (enc == null)
            {
                foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (go != null && go.GetComponent<EncounterController>() != null)
                    {
                        SerializedObject probe = new SerializedObject(go.GetComponent<EncounterController>());
                        SerializedProperty nm = probe.FindProperty("encounterName");
                        if (nm != null && nm.stringValue == "Босс") { enc = go; break; }
                    }
            }

            if (enc != null)
            {
                EncounterController c = enc.GetComponent<EncounterController>();
                SerializedObject so = new SerializedObject(c);
                SerializedProperty enemies = so.FindProperty("enemies");
                enemies.arraySize = 1;
                enemies.GetArrayElementAtIndex(0).objectReferenceValue = boss;
                so.ApplyModifiedPropertiesWithoutUndo();
                log.Add("Encounter_Босс: в enemies прописан Z4A_Boss (было пусто); gates не трогал — ограды ArenaFence остаются стоять");
            }
            else log.Add("EncounterController с encounterName «Босс» не найден — не связывал");
        }
        catch (System.Exception e) { Debug.LogError(Tag + "ОШИБКА: " + e); EditorApplication.Exit(3); return; }

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        foreach (string s in log) Debug.Log(Tag + s);
        Debug.Log(Tag + "saved=" + saved + " actions=" + log.Count);
        EditorApplication.Exit(saved ? 0 : 4);
    }
    /// <summary>Доделка: убрать секции ограды из центра арены, чтобы босс читался.</summary>
    [MenuItem("Hamster/Assembly/T-0038 boss readability")]
    public static void Run2()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError(Tag + "сцена не открылась"); EditorApplication.Exit(2); return; }

        List<GameObject> doomed = new List<GameObject>();
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (go == null || go.name != "Z4A_FencePiece") continue;
            float x = go.transform.position.x;
            if (x >= 640f && x <= 670f) doomed.Add(go);
        }
        foreach (GameObject go in doomed) if (go != null) Object.DestroyImmediate(go);
        log.Add("арена: снято секций ограды из центра (640...670), чтобы босс не был перекрыт Props/100: " + doomed.Count);

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        foreach (string s in log) Debug.Log(Tag + s);
        Debug.Log(Tag + "saved=" + saved + " actions=" + log.Count);
        EditorApplication.Exit(saved ? 0 : 4);
    }
}
