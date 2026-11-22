using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Сквозная проверка коридора игрока по всему уровню 01.
/// Для каждого X и каждой высоты тела проверяет, свободен ли объём размером героя (1.85×1.35).
/// Всё, что пересекает свободное пространство над поверхностью и не является полом, — препятствие.
/// Ничего не меняет, печатает отчёт-кластеры.
/// </summary>
public static class LevelCorridorSweep
{
    private const float MinX = -29f;
    private const float MaxX = 697f;
    private const float Step = 0.25f;
    private static readonly Vector2 BodySize = new Vector2(1.85f, 1.35f);

    [MenuItem("Tools/Хомяк/Проверка: коридор игрока по всему уровню")]
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Level01_Full.unity", OpenSceneMode.Single);
        Physics2D.SyncTransforms();

        RoomDefinition[] rooms = AssetDatabase.FindAssets("t:RoomDefinition")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<RoomDefinition>)
            .Where(r => r != null)
            .OrderBy(r => r.RoomId)
            .ToArray();

        Collider2D[] all = Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        var sb = new StringBuilder();
        sb.AppendLine("=== CORRIDOR SWEEP (тело 1.85x1.35, шаг " + Step + ") ===");

        var blockers = new List<string>();
        int previousKey = int.MinValue;
        float clusterStart = 0f;
        float clusterEnd = 0f;
        var clusterNames = new HashSet<string>();

        for (float x = MinX; x <= MaxX; x += Step)
        {
            float surface = SurfaceAt(rooms, x);
            if (surface < -50f) continue;

            // Три уровня тела: ноги, центр, голова.
            for (int level = 0; level < 3; level++)
            {
                float centerY = surface + 0.68f + level * 0.67f;
                Vector2 point = new Vector2(x, centerY);
                Collider2D[] hits = Physics2D.OverlapBoxAll(point, BodySize * 0.85f, 0f);

                foreach (Collider2D hit in hits)
                {
                    if (hit == null || hit.isTrigger) continue;
                    string n = hit.gameObject.name;
                    if (n.Contains("Hamster") || n.Contains("Girl")) continue;
                    if (IsFloor(hit, surface)) continue;
                    if (hit.GetComponent<HyenaAI>() != null || hit.GetComponent<Health>() != null) continue;

                    if (!clusterNames.Contains(n)) clusterNames.Add(n);
                    int key = Mathf.RoundToInt(x * 4f);
                    if (key != previousKey + 1 && key != previousKey)
                    {
                        if (clusterNames.Count > 0)
                            blockers.Add(string.Format("BLOCK x[{0:F1}..{1:F1}] объекты: {2}",
                                clusterStart, clusterEnd, string.Join(",", clusterNames.Take(6))));
                        clusterStart = x;
                        clusterNames.Clear();
                        clusterNames.Add(n);
                    }
                    previousKey = key;
                    clusterEnd = x;
                }
            }
        }

        if (clusterNames.Count > 0)
            blockers.Add(string.Format("BLOCK x[{0:F1}..{1:F1}] объекты: {2}",
                clusterStart, clusterEnd, string.Join(",", clusterNames.Take(6))));

        if (blockers.Count == 0) sb.AppendLine("препятствий в коридоре не найдено");
        foreach (string line in blockers) sb.AppendLine(line);

        Debug.Log(sb.ToString());
    }

    private static bool IsFloor(Collider2D col, float surface)
    {
        Bounds b = col.bounds;
        // Пол — любой коллайдер, чей верх не выше ступени 0.55 над поверхностью комнаты.
        return b.max.y <= surface + 0.55f;
    }

    private static float SurfaceAt(RoomDefinition[] rooms, float x)
    {
        foreach (RoomDefinition room in rooms)
            if (x >= room.WorldMinX && x < room.WorldMaxX)
                return room.SurfaceY;
        return -100f;
    }
}
