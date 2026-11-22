using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Диагностика Зоны II: коллайдеры-стены, зоны падения, чекпоинты. Ничего не меняет.</summary>
public static class DiagnoseZone2
{
    [MenuItem("Tools/Хомяк/Диагностика: Зона II (стены, падения, чекпоинты)")]
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Level01_Full.unity", OpenSceneMode.Single);

        Debug.Log("=== ТВЁРДЫЕ КОЛЛАЙДЕРЫ В x 300..430, y -10..15 ===");
        foreach (Collider2D col in Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (col == null || col.isTrigger) continue;
            Bounds b = col.bounds;
            if (b.max.x < 300f || b.min.x > 430f) continue;
            if (b.max.y < -10f || b.min.y > 15f) continue;
            string path = col.transform.name;
            Transform t = col.transform.parent;
            int guard = 0;
            while (t != null && guard++ < 4) { path = t.name + "/" + path; t = t.parent; }
            Debug.Log(string.Format("COL {0} {1} bounds x[{2:F1}..{3:F1}] y[{4:F1}..{5:F1}] size={6} trigger={7} [{8}]",
                col.GetType().Name, col.name, b.min.x, b.max.x, b.min.y, b.max.y, b.size, col.isTrigger, path));
        }

        Debug.Log("=== ЗОНЫ ПАДЕНИЯ ===");
        foreach (FallRespawnZone zone in Object.FindObjectsByType<FallRespawnZone>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Collider2D c = zone.GetComponent<Collider2D>();
            Bounds b = c != null ? c.bounds : new Bounds(zone.transform.position, Vector3.zero);
            Debug.Log(string.Format("FALL {0} x[{1:F1}..{2:F1}] y[{3:F1}..{4:F1}] parent={5}",
                zone.name, b.min.x, b.max.x, b.min.y, b.max.y, zone.transform.parent != null ? zone.transform.parent.name : "-"));
        }
        foreach (FallZone zone in Object.FindObjectsByType<FallZone>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Collider2D c = zone.GetComponent<Collider2D>();
            Bounds b = c != null ? c.bounds : new Bounds(zone.transform.position, Vector3.zero);
            Debug.Log(string.Format("FALLZONE {0} x[{1:F1}..{2:F1}] y[{3:F1}..{4:F1}]", zone.name, b.min.x, b.max.x, b.min.y, b.max.y));
        }

        Debug.Log("=== ЧЕКПОИНТЫ ===");
        foreach (RoomCheckpoint cp in Object.FindObjectsByType<RoomCheckpoint>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SerializedObject so = new SerializedObject(cp);
            int index = so.FindProperty("checkpointIndex")?.intValue ?? -1;
            string label = so.FindProperty("checkpointLabel")?.stringValue ?? "?";
            Debug.Log(string.Format("CP index={0} label={1} pos={2} parent={3}", index, label, cp.transform.position, cp.transform.parent?.name));
        }

        Debug.Log("=== ВОДА (границы) ===");
        foreach (SpriteRenderer r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (r == null || r.sprite == null) continue;
            if (!r.name.StartsWith("Z2_Water") && !r.name.Contains("Water")) continue;
            Bounds b = r.bounds;
            if (b.max.x < 280f || b.min.x > 430f) continue;
            Debug.Log(string.Format("WATER {0} x[{1:F1}..{2:F1}] y[{3:F1}..{4:F1}]", r.name, b.min.x, b.max.x, b.min.y, b.max.y));
        }

        Debug.Log("=== ГРАНИЦЫ УРОВНЯ ===");
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t == null) continue;
            if (!(t.name.Contains("Boundary") || t.name.Contains("Wall") || t.name.Contains("Wall_"))) continue;
            Debug.Log(string.Format("BOUND {0} pos={1} active={2}", t.name, t.position, t.gameObject.activeSelf));
        }
    }
}
