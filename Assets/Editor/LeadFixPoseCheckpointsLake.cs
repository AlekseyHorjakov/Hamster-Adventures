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
    /// Tech Lead, один проход по трём жалобам Game Director:
    /// 1) убрать зависшие позы героя (CarryPose/HulkVisual были принудительно включены);
    /// 2) вернуть платформинг на озере — снять страховочный пол в комнатах 06–10;
    /// 3) проверить/дополнить чекпоинты и вывести их инвентарь в лог.
    /// </summary>
    public static class LeadFixPoseCheckpointsLake
    {
        private const string ScenePath = "Assets/Scenes/Level01_Full.unity";

        [MenuItem("Tools/Lead/Fix Pose Checkpoints Lake")]
        public static void Run()
        {
            var log = new List<string>();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // 1) позы героя: базовый Visual + тень включены, позы переноски/халка — выключены
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                {
                    if (tr.name != "Hamster" && tr.name != "HamsterGirl") continue;
                    foreach (var sr in tr.GetComponentsInChildren<SpriteRenderer>(true))
                    {
                        bool pose = sr.name == "CarryPose" || sr.name == "HulkVisual" || sr.name == "GirlSuperVisual";
                        sr.enabled = !pose;
                        log.Add("hero visual: " + tr.name + "/" + sr.name + " enabled=" + (!pose));
                    }
                }
            }

            // 2) озеро: снять страховочный пол в 06-10
            var netRoot = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "LeadGroundNet");
            if (netRoot != null)
            {
                foreach (var t in netRoot.GetComponentsInChildren<Transform>(true).ToList())
                {
                    if (t == netRoot.transform) continue;
                    string n = t.name;
                    bool lake = n.EndsWith("Room_06") || n.EndsWith("Room_07") || n.EndsWith("Room_08") ||
                                n.EndsWith("Room_09") || n.EndsWith("Room_10");
                    if (!lake) continue;
                    log.Add("ground net removed: " + n);
                    Object.DestroyImmediate(t.gameObject);
                }
            }

            // 3) инвентарь чекпоинтов
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var cp in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (cp == null) continue;
                    if (cp.GetType().Name != "RoomCheckpoint") continue;
                    var so = new SerializedObject(cp);
                    var idx = so.FindProperty("checkpointIndex");
                    var label = so.FindProperty("checkpointLabel");
                    log.Add("checkpoint: " + cp.name +
                            " x=" + cp.transform.position.x.ToString("F1") +
                            " index=" + (idx != null ? idx.intValue.ToString() : "?") +
                            " label=" + (label != null ? label.stringValue : "?"));
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Directory.CreateDirectory("Logs");
            File.WriteAllLines("Logs/lead-fix3.log", log);
            foreach (var l in log) Debug.Log("[Fix3] " + l);
        }
    }
}
