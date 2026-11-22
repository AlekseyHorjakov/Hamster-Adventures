using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Полный дамп уровня 01 для аудита: комнаты, проходимость по X, зоны падения, чекпоинты, враги.
/// Ничего не меняет. Результат — в лог, дальше анализируется текстом.
/// </summary>
public static class DiagnoseLevel01
{
    [MenuItem("Tools/Хомяк/Диагностика: полный уровень 01")]
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Level01_Full.unity", OpenSceneMode.Single);
        var sb = new StringBuilder();
        sb.AppendLine("=== ROOMS ===");

        Transform rooms = GameObject.Find("Rooms").transform;
        var roomDefs = AssetDatabase.FindAssets("t:RoomDefinition")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<RoomDefinition>)
            .Where(r => r != null)
            .OrderBy(r => r.RoomId)
            .ToArray();

        foreach (RoomDefinition room in roomDefs)
            sb.AppendLine(string.Format("ROOM {0,2} {1} x[{2:F0}..{3:F0}] surfaceY={4:F1} zone={5}",
                room.RoomId, room.DisplayName, room.WorldMinX, room.WorldMaxX, room.SurfaceY, room.ZoneId));

        sb.AppendLine("=== SOLID TOPS (по комнатам, верхние линии) ===");
        Collider2D[] solids = Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .Where(c => c != null && !c.isTrigger).ToArray();

        foreach (Transform roomRoot in rooms.Cast<Transform>().OrderBy(t => t.name))
        {
            var tops = solids
                .Where(c => c.transform.IsChildOf(roomRoot))
                .Select(c => c.bounds)
                .Select(b => string.Format("x[{0:F1}..{1:F1}] top={2:F1}", b.min.x, b.max.x, b.max.y))
                .Distinct()
                .OrderBy(s => s)
                .ToArray();
            if (tops.Length == 0) continue;
            sb.AppendLine("-- " + roomRoot.name + " (" + tops.Length + ")");
            foreach (string top in tops) sb.AppendLine("   " + top);
        }

        sb.AppendLine("=== FALL COVERAGE ===");
        var falls = Object.FindObjectsByType<FallRespawnZone>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Select(z => z.GetComponent<Collider2D>())
            .Where(c => c != null)
            .Select(c => c.bounds)
            .OrderBy(b => b.min.x)
            .ToArray();
        foreach (Bounds b in falls)
            sb.AppendLine(string.Format("FALL x[{0:F0}..{1:F0}] y[{2:F1}..{3:F1}]", b.min.x, b.max.x, b.min.y, b.max.y));

        sb.AppendLine("=== GAPS В ЗОНЕ II (водная полоса x 195..392) ===");
        var waterTops = solids
            .Where(c => c.bounds.max.x > 195f && c.bounds.min.x < 392f && c.bounds.max.y > -4f && c.bounds.max.y < 10f)
            .Select(c => c.bounds)
            .OrderBy(b => b.min.x)
            .ToArray();
        float cursor = 195f;
        foreach (Bounds b in waterTops)
        {
            if (b.min.x - cursor > 3.6f)
                sb.AppendLine(string.Format("GAP x[{0:F1}..{1:F1}] width={2:F1}", cursor, b.min.x, b.min.x - cursor));
            cursor = Mathf.Max(cursor, b.max.x);
        }
        if (392f - cursor > 3.6f)
            sb.AppendLine(string.Format("GAP x[{0:F1}..392] width={1:F1}", cursor, 392f - cursor));

        sb.AppendLine("=== CHECKPOINTS ===");
        foreach (RoomCheckpoint cp in Object.FindObjectsByType<RoomCheckpoint>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SerializedObject so = new SerializedObject(cp);
            sb.AppendLine(string.Format("CP index={0} label={1} pos={2}",
                so.FindProperty("checkpointIndex")?.intValue ?? -1,
                so.FindProperty("checkpointLabel")?.stringValue ?? "?",
                cp.transform.position));
        }

        sb.AppendLine("=== ENEMIES ===");
        foreach (HyenaAI hyena in Object.FindObjectsByType<HyenaAI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            sb.AppendLine(string.Format("HYENA {0} pos={1} active={2}", hyena.name, hyena.transform.position, hyena.gameObject.activeInHierarchy));
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t == null) continue;
            if (t.name.Contains("Pike")) sb.AppendLine(string.Format("PIKE {0} pos={1} scale={2}", t.name, t.position, t.localScale.x));
            if (t.name.Contains("HyenaBoss_Arena")) sb.AppendLine(string.Format("BOSS {0} pos={1} active={2}", t.name, t.position, t.gameObject.activeInHierarchy));
        }

        sb.AppendLine("=== TRIGGERS ===");
        var triggers = Object.FindObjectsByType<RoomTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .OrderBy(t => t.transform.position.x).ToArray();
        foreach (RoomTrigger trigger in triggers)
            sb.AppendLine(string.Format("TRIG {0} x={1:F0}", trigger.name, trigger.transform.position.x));

        Debug.Log(sb.ToString());
    }
}
