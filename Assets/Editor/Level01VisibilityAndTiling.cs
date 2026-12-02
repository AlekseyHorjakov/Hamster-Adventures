using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Правка: видимость героя (декор за Characters) + земля/вода/лес без растяжки (Tiled 1:1).</summary>
public static class Level01VisibilityAndTiling
{
    const string ScenePath = "Assets/Scenes/Level01_Full.unity";
    const string Tag = "[VIS] ";
    static readonly List<string> log = new List<string>();

    [MenuItem("Hamster/Assembly/visibility + tiling")]
    public static void Run()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) { Debug.LogError(Tag + "сцена не открылась"); EditorApplication.Exit(2); return; }

        try
        {
            MoveTallDecorBehindHero();
            TileStretched();
        }
        catch (System.Exception e) { Debug.LogError(Tag + "ОШИБКА: " + e); EditorApplication.Exit(3); return; }

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        foreach (string s in log) Debug.Log(Tag + s);
        Debug.Log(Tag + "saved=" + saved + " actions=" + log.Count);
        EditorApplication.Exit(saved ? 0 : 4);
    }

    // 1) высокий декор на Props/FX/Foreground -> Mid (за героем)
    static void MoveTallDecorBehindHero()
    {
        List<SpriteRenderer> all = new List<SpriteRenderer>();
        foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (sr != null) all.Add(sr);

        int moved = 0, kept = 0, fg = 0;
        foreach (SpriteRenderer sr in all)
        {
            string layer = sr.sortingLayerName;
            if (layer != "Props" && layer != "FX" && layer != "Foreground") continue;

            Bounds b = sr.bounds;
            bool inHeroZone = b.max.y > 0.0f && b.min.y < 3.5f;
            bool tall = b.max.y > 3.0f;

            if (layer == "Foreground")
            {
                // полноэкранная картинка (покрывает и верх и низ) — убираем с глаз
                if (b.size.y > 6f && b.size.x > 20f) { sr.enabled = false; fg++; }
                else kept++;
                continue;
            }

            if (tall && inHeroZone)
            {
                sr.sortingLayerName = "Mid";
                sr.sortingOrder = Mathf.Clamp(sr.sortingOrder, -12, -3);
                moved++;
            }
            else kept++;
        }
        log.Add("декор: высоких объектов переведено на Mid — " + moved + "; низкий реквизит остался на Props — " + kept + "; полноэкранных Foreground отключено — " + fg);
    }

    // 2) грунт/вода/дальний лес: tiling 1:1 вместо растяжки
    static void TileStretched()
    {
        string[] names = { "Z3A_Ground", "Z2A_DeepFill", "Z2A_WaterZone", "Z3A_ForestFar", "Z4A_Forest", "Z3A_Canopy", "Z2A_WaterZoneSurface" };
        int tiled = 0;

        foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (sr == null) continue;
            bool match = false;
            foreach (string n in names) if (sr.gameObject.name == n) { match = true; break; }
            if (!match) continue;
            if (sr.sprite == null) continue;

            Vector3 s = sr.transform.localScale;
            if (Mathf.Abs(s.x) < 3f && Mathf.Abs(s.y) < 3f) continue;

            Vector2 native = sr.sprite.bounds.size;
            float w = Mathf.Abs(s.x) * native.x;
            float h = Mathf.Abs(s.y) * native.y;

            Vector3 centerWorld = sr.bounds.center;

            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.transform.localScale = Vector3.one;
            sr.size = new Vector2(w, h);
            sr.transform.position = new Vector3(centerWorld.x, centerWorld.y, sr.transform.position.z);
            tiled++;
        }
        log.Add("тайлинг 1:1 применён к " + tiled + " объектам (Z3A_Ground, Z2A_DeepFill, Z2A_WaterZone, Z3A_ForestFar, Z4A_Forest, Z3A_Canopy, Z2A_WaterZoneSurface); небо оставлено растянутым");
    }
}
