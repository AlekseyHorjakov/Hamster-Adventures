using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Поиск вертикальных препятствий над проходимой поверхностью по всему уровню 01.
/// Для каждого X: находим локальный пол (самый высокий коллайдер под точкой),
/// затем пробуем «пройти» телом 1.85×1.35 на трёх высотах и сообщаем обо всём,
/// что перекрывает проход (кроме самого пола и уступов ниже 1.3).
/// </summary>
public static class LevelWallSweep
{
    private const float MinX = -29f;
    private const float MaxX = 697f;
    private const float Step = 0.2f;

    [MenuItem("Tools/Хомяк/Проверка: вертикальные препятствия (стены)")]
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Level01_Full.unity", OpenSceneMode.Single);
        Physics2D.SyncTransforms();

        Collider2D[] all = Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(c => c != null && !c.isTrigger)
            .Where(c => c.gameObject.name.IndexOf("Hamster", System.StringComparison.Ordinal) < 0)
            .Where(c => c.GetComponent<HyenaAI>() == null)
            .ToArray();

        var sb = new StringBuilder();
        sb.AppendLine("=== WALL SWEEP ===");

        var report = new List<string>();
        string activeName = null;
        float startX = 0f, endX = 0f;

        for (float x = MinX; x <= MaxX; x += Step)
        {
            float floorTop = LocalFloor(all, x);
            if (floorTop < -20f) continue;

            string blocker = null;
            foreach (float probeY in new[] { floorTop + 0.7f, floorTop + 1.4f, floorTop + 2.1f })
            {
                foreach (Collider2D col in Physics2D.OverlapBoxAll(new Vector2(x, probeY), new Vector2(1.6f, 0.5f), 0f))
                {
                    if (col == null || col.isTrigger) continue;
                    if (col.gameObject.name.IndexOf("Hamster", System.StringComparison.Ordinal) >= 0) continue;
                    if (col.GetComponent<HyenaAI>() != null) continue;
                    Bounds b = col.bounds;
                    if (b.max.y <= floorTop + 0.4f) continue;   // это пол
                    if (b.max.y <= floorTop + 1.35f) continue;  // уступ, на который запрыгиваем
                    blocker = col.gameObject.name;
                    break;
                }
                if (blocker != null) break;
            }

            if (blocker != null)
            {
                if (activeName != null && blocker != activeName && x - endX > 1.2f)
                {
                    report.Add(string.Format("WALL x[{0:F1}..{1:F1}] {2}", startX, endX, activeName));
                    activeName = blocker;
                    startX = x;
                }
                else
                {
                    if (activeName == null) { activeName = blocker; startX = x; }
                }
                endX = x;
            }
            else if (activeName != null && x - endX > 1.2f)
            {
                report.Add(string.Format("WALL x[{0:F1}..{1:F1}] {2}", startX, endX, activeName));
                activeName = null;
            }
        }

        if (activeName != null)
            report.Add(string.Format("WALL x[{0:F1}..{1:F1}] {2}", startX, endX, activeName));

        if (report.Count == 0) sb.AppendLine("вертикальных препятствий не найдено");
        foreach (string line in report) sb.AppendLine(line);

        Debug.Log(sb.ToString());
    }

    private static float LocalFloor(Collider2D[] all, float x)
    {
        float best = -1000f;
        foreach (Collider2D col in all)
        {
            Bounds b = col.bounds;
            if (x < b.min.x || x > b.max.x) continue;
            if (b.max.y > best) best = b.max.y;
        }
        return best;
    }
}
