using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StudioFix
{
    /// <summary>
    /// Tech Lead: правит камеру (биндинги комнат 01-05) и растянутый грунт (перевод в tiling 1:1).
    /// Запуск: Unity.exe -batchmode -quit -projectPath <proj> -executeMethod StudioFix.LeadFixCameraAndGround.FixAll
    /// </summary>
    public static class LeadFixCameraAndGround
    {
        private const string ScenePath = "Assets/Scenes/Level01_Full.unity";

        [MenuItem("Tools/Lead/Fix Camera And Ground")]
        public static void FixAll()
        {
            var log = new List<string>();
            FixRoomCameraBounds(log);
            FixStretchedGround(log);
            File.WriteAllLines("Logs/lead-fix.log", log);
            foreach (var l in log) Debug.Log("[LeadFix] " + l);
        }

        // 1) Камера: у комнат 01-05 bиндинг по X шириной ~0.4 unit -> камера не едет за героем.
        private static void FixRoomCameraBounds(List<string> log)
        {
            var guids = AssetDatabase.FindAssets("t:RoomDefinition", new[] { "Assets/Level/Rooms" });
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var def = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                if (def == null) continue;

                var so = new SerializedObject(def);
                var minP = so.FindProperty("cameraBoundsMin");
                var maxP = so.FindProperty("cameraBoundsMax");
                var wmin = so.FindProperty("worldMinX");
                var wmax = so.FindProperty("worldMaxX");
                if (minP == null || maxP == null || wmin == null || wmax == null) continue;

                float width = maxP.vector2Value.x - minP.vector2Value.x;
                float roomWidth = wmax.floatValue - wmin.floatValue;
                if (width >= roomWidth - 1f) continue; // уже нормальная

                var min = minP.vector2Value;
                var max = maxP.vector2Value;
                min.x = wmin.floatValue;
                max.x = wmax.floatValue;
                minP.vector2Value = min;
                maxP.vector2Value = max;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(def);
                log.Add("camera " + Path.GetFileName(path) + ": width " + width.ToString("F2", CultureInfo.InvariantCulture) +
                        " -> " + roomWidth.ToString("F2", CultureInfo.InvariantCulture));
            }
            AssetDatabase.SaveAssets();
        }

        // 2) Грунт: растянутые SpriteRenderer переводим в Tiled (масштаб 1:1, size = исходный размер * старый масштаб).
        private static void FixStretchedGround(List<string> log)
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var changed = 0;
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (sr.sprite == null) continue;
                    var scale = sr.transform.localScale;
                    bool stretched = Mathf.Abs(scale.x) > 1.6f || Mathf.Abs(scale.y) > 1.6f;
                    if (!stretched) continue;

                    string n = sr.name.ToLowerInvariant();
                    bool looksGround = n.Contains("ground") || n.Contains("soil") || n.Contains("dirt") ||
                                       n.Contains("fill") || n.Contains("terra") || n.Contains("pavement");
                    if (!looksGround) continue;

                    if (sr.drawMode == SpriteDrawMode.Sliced || sr.drawMode == SpriteDrawMode.Tiled)
                    {
                        // уже tiled: просто убираем растяжение, размер остаётся
                        log.Add("ground(skip, already " + sr.drawMode + ") " + sr.name +
                                " scale=" + scale.x.ToString("F2", CultureInfo.InvariantCulture));
                        continue;
                    }

                    var worldSize = new Vector2(sr.sprite.bounds.size.x * Mathf.Abs(scale.x),
                                                sr.sprite.bounds.size.y * Mathf.Abs(scale.y));
                    sr.drawMode = SpriteDrawMode.Tiled;
                    sr.tileMode = SpriteTileMode.Continuous;
                    sr.transform.localScale = new Vector3(1f, 1f, 1f);
                    sr.size = worldSize;
                    changed++;
                    log.Add("ground " + sr.name + ": scale " + scale.x.ToString("F2", CultureInfo.InvariantCulture) +
                            " -> tiled size " + worldSize.x.ToString("F2", CultureInfo.InvariantCulture) + " x " +
                            worldSize.y.ToString("F2", CultureInfo.InvariantCulture));
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.Add("ground objects converted: " + changed);
        }
    }
}
