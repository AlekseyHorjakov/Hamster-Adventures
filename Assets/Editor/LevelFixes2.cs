using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Точечные фиксы по игре: посадка разрушаемых на землю, слой наград под персонажем,
/// приведение чекпоинт-костров к нормальному размеру (пламя не больше 0.9 юнита, с основанием).
/// </summary>
public static class LevelFixes2
{
    private const string ScenePath = "Assets/Scenes/Level01_Full.unity";

    [MenuItem("Tools/Хомяк/Фиксы: награды, разрушаемые, костры")]
    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Physics2D.SyncTransforms();

        int acorns = 0, breakables = 0, campfires = 0;

        // 1. Награды — под персонажем (Ground/9), иначе желудь рисуется поверх головы.
        foreach (RewardPickup reward in Object.FindObjectsByType<RewardPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SpriteRenderer r = reward.GetComponentInChildren<SpriteRenderer>();
            if (r == null) continue;
            r.sortingLayerName = "Ground";
            r.sortingOrder = 9;
            EditorUtility.SetDirty(r);
            acorns++;
        }

        // 2. Разрушаемые — низ визуала строго на полу.
        foreach (BreakableProp prop in Object.FindObjectsByType<BreakableProp>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SpriteRenderer r = prop.GetComponentInChildren<SpriteRenderer>();
            if (r == null) continue;
            float floor = FloorTopBelow(prop.transform.position);
            if (floor < -50f) continue;
            float delta = floor - r.bounds.min.y;
            if (Mathf.Abs(delta) < 0.05f) continue;
            prop.transform.position += new Vector3(0f, delta, 0f);
            Physics2D.SyncTransforms();
            breakables++;
        }

        // 3. Костры-чекпоинты: пламя не больше 0.9 юнита, основание на земле.
        foreach (RoomCheckpoint cp in Object.FindObjectsByType<RoomCheckpoint>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Transform flame = cp.transform.Find("Flame");
            if (flame != null)
            {
                SpriteRenderer fr = flame.GetComponent<SpriteRenderer>();
                if (fr != null && fr.sprite != null)
                {
                    float s = 0.9f / Mathf.Max(0.01f, fr.sprite.bounds.size.y);
                    flame.localScale = Vector3.one * s;
                    flame.localPosition = new Vector3(0f, 1.35f, 0f);
                }
            }

            Transform basePart = cp.transform.Find("Base");
            if (basePart != null)
            {
                SpriteRenderer br = basePart.GetComponent<SpriteRenderer>();
                if (br != null && br.sprite != null)
                {
                    float s = 1.1f / Mathf.Max(0.01f, br.sprite.bounds.size.y);
                    basePart.localScale = Vector3.one * s;
                    basePart.localPosition = new Vector3(0f, 0.55f, 0f);
                }
            }
            campfires++;
        }

        Debug.Log("[Fixes2] наград: " + acorns + ", разрушаемых посажено: " + breakables + ", костров выправлено: " + campfires);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    private static float FloorTopBelow(Vector3 from)
    {
        RaycastHit2D[] hits = Physics2D.RaycastAll(new Vector2(from.x, from.y + 4f), Vector2.down, 40f);
        float best = -1000f;
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null || hit.collider.isTrigger) continue;
            if (hit.collider.GetComponent<BreakableProp>() != null) continue;
            if (hit.collider.GetComponent<HyenaAI>() != null) continue;
            if (hit.collider.bounds.max.y > best && hit.collider.bounds.max.y <= from.y + 4f) best = hit.collider.bounds.max.y;
        }
        return best;
    }
}
