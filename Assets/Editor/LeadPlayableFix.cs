using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StudioFix
{
    /// <summary>
    /// Tech Lead: (1) герой всегда поверх декора и всегда видим; (2) страховочный пол по комнатам
    /// (top = surfaceY из RoomDefinition), чтобы маршрут не «начинался сначала» из-за провалов.
    /// Запуск: -executeMethod StudioFix.LeadPlayableFix.Run
    /// </summary>
    public static class LeadPlayableFix
    {
        private const string ScenePath = "Assets/Scenes/Level01_Full.unity";
        private const string GroundNetRoot = "LeadGroundNet";

        [MenuItem("Tools/Lead/Playable Fix")]
        public static void Run()
        {
            var log = new List<string>();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            FixHeroVisibility(scene, log);
            BuildGroundNet(scene, log);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Directory.CreateDirectory("Logs");
            File.WriteAllLines("Logs/lead-playable.log", log);
            foreach (var l in log) Debug.Log("[Playable] " + l);
        }

        private static void FixHeroVisibility(Scene scene, List<string> log)
        {
            int layerId = SortingLayer.NameToID("Characters");
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                {
                    if (tr.name != "Hamster" && tr.name != "HamsterGirl") continue;
                    var renderers = tr.GetComponentsInChildren<SpriteRenderer>(true);
                    foreach (var sr in renderers)
                    {
                        sr.sortingLayerID = layerId;
                        sr.sortingOrder = 20;
                        sr.enabled = true;
                        sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, 1f);
                        log.Add("hero layer: " + tr.name + " / " + sr.name + " -> Characters/20 enabled");
                    }
                }
            }
        }

        private static void BuildGroundNet(Scene scene, List<string> log)
        {
            var old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == GroundNetRoot);
            if (old != null) Object.DestroyImmediate(old);

            var root = new GameObject(GroundNetRoot);
            var guids = AssetDatabase.FindAssets("t:RoomDefinition", new[] { "Assets/Level/Rooms" });
            int made = 0;
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var def = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                if (def == null) continue;
                var so = new SerializedObject(def);
                var wmin = so.FindProperty("worldMinX");
                var wmax = so.FindProperty("worldMaxX");
                var sy = so.FindProperty("surfaceY");
                if (wmin == null || wmax == null || sy == null) continue;

                float minX = wmin.floatValue, maxX = wmax.floatValue, surfaceY = sy.floatValue;
                float width = maxX - minX;
                if (width <= 1f) continue;

                var go = new GameObject("LeadGroundNet_" + Path.GetFileNameWithoutExtension(path));
                go.transform.SetParent(root.transform);
                go.transform.position = new Vector3((minX + maxX) * 0.5f, surfaceY - 4f, 0f);
                var col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(width, 8f);
                made++;
                log.Add("ground net: " + Path.GetFileNameWithoutExtension(path) +
                        " x " + minX.ToString("F1") + ".." + maxX.ToString("F1") +
                        " top " + surfaceY.ToString("F2"));
            }
            log.Add("ground nets: " + made);
        }
    }
}
