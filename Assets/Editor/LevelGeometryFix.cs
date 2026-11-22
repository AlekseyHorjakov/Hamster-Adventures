using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Правки геометрии по разбору Gameplay Programmer и QA:
/// высоты платформ тропы, посадка врагов на пол, посадка костров-чекпоинтов на землю.
/// Идемпотентно, ничего не удаляет.
/// </summary>
public static class LevelGeometryFix
{
    private const string ScenePath = "Assets/Scenes/Level01_Full.unity";

    [MenuItem("Tools/Хомяк/Геометрия: высоты платформ, враги и костры на землю")]
    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Physics2D.SyncTransforms();

        // 1. Платформы тропы: ступени 1.25–1.65 при лимите прыжка 2.04 → опускаем.
        LowerTop("Z3_Path_Platform_1", 6.05f);
        LowerTop("Z3_Path_Platform_2", 6.30f);
        LowerTop("Z3_Path_Platform_3", 6.55f);

        // 2. Враги: низ коллайдера на верх пола под ними.
        int grounded = 0;
        foreach (var hyena in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (hyena == null || hyena.GetType().Name != "HyenaAI") continue;
            Collider2D col = hyena.GetComponent<Collider2D>();
            if (col == null) continue;
            float floorTop = FloorTopBelow(hyena.transform.position);
            if (floorTop < -50f) continue;
            float delta = floorTop - col.bounds.min.y;
            if (Mathf.Abs(delta) < 0.05f) continue;
            Vector3 p = hyena.transform.position;
            hyena.transform.position = new Vector3(p.x, p.y + delta, p.z);
            grounded++;
        }

        // 3. Костры-чекпоинты: ставим на пол, а не в воздух.
        int camps = 0;
        foreach (RoomCheckpoint cp in Object.FindObjectsByType<RoomCheckpoint>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (cp == null) continue;
            float floorTop = FloorTopBelow(cp.transform.position + Vector3.up * 0.2f);
            if (floorTop < -50f) continue;
            Vector3 p = cp.transform.position;
            if (Mathf.Abs(p.y - floorTop) < 0.05f) continue;
            cp.transform.position = new Vector3(p.x, floorTop, p.z);
            camps++;
        }

        Debug.Log("[GeometryFix] врагов посажено: " + grounded + ", костров: " + camps);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    /// <summary>Двигает объект по Y так, чтобы верх его коллайдера стал равен новому top.</summary>
    private static void LowerTop(string name, float newTop)
    {
        GameObject go = GameObject.Find(name);
        if (go == null)
        {
            Debug.LogWarning("[GeometryFix] не найден " + name);
            return;
        }
        Collider2D col = go.GetComponent<Collider2D>();
        if (col == null) return;
        float currentTop = col.bounds.max.y;
        float delta = newTop - currentTop;
        if (Mathf.Abs(delta) < 0.02f) return;
        go.transform.position += new Vector3(0f, delta, 0f);
        Physics2D.SyncTransforms();
        Debug.Log(string.Format("[GeometryFix] {0}: верх {1:F2} → {2:F2}", name, currentTop, newTop));
    }

    /// <summary>Ищет верх первого твёрдого коллайдера под точкой.</summary>
    private static float FloorTopBelow(Vector3 from)
    {
        RaycastHit2D[] hits = Physics2D.RaycastAll(new Vector2(from.x, from.y + 3f), Vector2.down, 40f);
        float best = -1000f;
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null || hit.collider.isTrigger) continue;
            if (hit.collider.GetComponent<HyenaAI>() != null) continue;
            float top = hit.collider.bounds.max.y;
            if (top <= from.y + 0.3f && top > best) best = top;
        }
        return best;
    }
}
