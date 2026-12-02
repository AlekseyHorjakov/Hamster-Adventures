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
    /// Tech Lead: чекпоинты стояли на y=0, а пол в зонах III стоит на y=6 — герой их не касался.
    /// Ставим каждый чекпоинт на surfaceY своей комнаты и даём триггер-коробку под рост героя.
    /// </summary>
    public static class LeadFixCheckpointHeights
    {
        private const string ScenePath = "Assets/Scenes/Level01_Full.unity";

        [MenuItem("Tools/Lead/Fix Checkpoint Heights")]
        public static void Run()
        {
            var log = new List<string>();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // комнаты: диапазон X + surfaceY
            var rooms = new List<(float min, float max, float surface)>();
            foreach (var guid in AssetDatabase.FindAssets("t:RoomDefinition", new[] { "Assets/Level/Rooms" }))
            {
                var def = AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (def == null) continue;
                var so = new SerializedObject(def);
                var wmin = so.FindProperty("worldMinX");
                var wmax = so.FindProperty("worldMaxX");
                var sy = so.FindProperty("surfaceY");
                if (wmin == null || wmax == null || sy == null) continue;
                rooms.Add((wmin.floatValue, wmax.floatValue, sy.floatValue));
            }

            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (mb == null || mb.GetType().Name != "RoomCheckpoint") continue;
                    float x = mb.transform.position.x;
                    var room = rooms.FirstOrDefault(r => x >= r.min - 1f && x <= r.max + 1f);
                    if (room.max <= room.min) { log.Add("checkpoint " + mb.name + ": room not found"); continue; }

                    var pos = mb.transform.position;
                    pos.y = room.surface;
                    mb.transform.position = pos;

                    var col = mb.GetComponent<BoxCollider2D>();
                    if (col == null) col = mb.gameObject.AddComponent<BoxCollider2D>();
                    col.isTrigger = true;
                    col.size = new Vector2(3f, 4f);
                    col.offset = new Vector2(0f, 1.5f);

                    log.Add("checkpoint " + mb.name + ": x=" + x.ToString("F1") +
                            " y=" + pos.y.ToString("F2") +
                            " trigger 3x4 offset(0,1.5)");
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Directory.CreateDirectory("Logs");
            File.WriteAllLines("Logs/lead-checkpoints.log", log);
            foreach (var l in log) Debug.Log("[Ckpt] " + l);
        }
    }
}
