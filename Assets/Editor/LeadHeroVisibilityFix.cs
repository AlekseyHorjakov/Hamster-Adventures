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
    /// Tech Lead: гарантирует, что герой не перекрыт. Любой не-UI SpriteRenderer, который
    /// рисуется ПОСЛЕ Characters и попадает в полосу маршрута героя (y 0..4), переводим на Mid (за героя).
    /// Запуск: -executeMethod StudioFix.LeadHeroVisibilityFix.Run
    /// </summary>
    public static class LeadHeroVisibilityFix
    {
        private const string ScenePath = "Assets/Scenes/Level01_Full.unity";
        private const string CharactersLayer = "Characters";
        private const string MidLayer = "Mid";
        private const string UiLayer = "UI";

        [MenuItem("Tools/Lead/Fix Hero Visibility")]
        public static void Run()
        {
            var log = new List<string>();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            int heroLayerValue = SortingLayer.GetLayerValueFromName(CharactersLayer);
            int uiLayerValue = SortingLayer.GetLayerValueFromName(UiLayer);
            int midId = SortingLayer.NameToID(MidLayer);
            int moved = 0;

            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (sr.sprite == null) continue;
                    int layerValue = SortingLayer.GetLayerValueFromID(sr.sortingLayerID);
                    if (layerValue <= heroLayerValue) continue;   // уже за героем
                    if (sr.sortingLayerName == UiLayer) continue; // HUD не трогаем

                    var b = sr.bounds;
                    if (b.max.y < 0.2f || b.min.y > 4.0f) continue; // выше/ниже полосы героя
                    if (b.max.x < -60f || b.min.x > 760f) continue; // вне уровня

                    string old = sr.sortingLayerName + "/" + sr.sortingOrder + " order";
                    sr.sortingLayerID = midId;
                    sr.sortingOrder = -5;
                    moved++;
                    log.Add("moved to Mid: " + sr.name + " [" + old + "] bounds x " +
                            b.min.x.ToString("F1") + ".." + b.max.x.ToString("F1") + " y " +
                            b.min.y.ToString("F1") + ".." + b.max.y.ToString("F1"));
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.Add("total moved: " + moved);
            Directory.CreateDirectory("Logs");
            File.WriteAllLines("Logs/lead-visibility.log", log);
            foreach (var l in log) Debug.Log("[VisFix] " + l);
        }
    }
}
