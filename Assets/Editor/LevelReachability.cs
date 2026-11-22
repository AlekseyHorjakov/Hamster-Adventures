using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Доказательство проходимости уровня 01: строит граф достижимости по верхним поверхностям
/// коллайдеров. Переход возможен, если разрыв ≤ 8 юнитов и перепад высот ≤ 3.6 (двойной прыжок).
/// Печатает, достижим ли финиш x≈694 и какие участки недостижимы.
/// </summary>
public static class LevelReachability
{
    private const float MaxGap = 8f;      // обычный прыжок по горизонтали
    private const float MaxRise = 3.6f;   // двойной прыжок по высоте
    private const float MaxDrop = 12f;    // падение вниз допустимо любое разумное

    private struct Deck
    {
        public float minX, maxX, top;
        public string name;
    }

    [MenuItem("Tools/Хомяк/Проверка: достижимость финиша (граф поверхностей)")]
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Level01_Full.unity", OpenSceneMode.Single);
        Physics2D.SyncTransforms();

        var decks = Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(c => c != null && !c.isTrigger)
            .Where(c => c.gameObject.name.IndexOf("Hamster", System.StringComparison.Ordinal) < 0)
            .Where(c => c.GetComponent<HyenaAI>() == null)
            .Where(c => c.bounds.size.y < 12f)   // исключаем стены-заглушки уровня
            .Select(c => new Deck
            {
                minX = c.bounds.min.x,
                maxX = c.bounds.max.x,
                top = c.bounds.max.y,
                name = c.gameObject.name
            })
            .Where(d => d.maxX - d.minX > 0.2f)
            .OrderBy(d => d.minX)
            .ToList();

        // Стартовая площадка — самая левая поверхность около x=-22.
        int start = decks.FindIndex(d => d.minX <= -22f && d.maxX >= -20f);
        if (start < 0)
        {
            Debug.LogError("[Reach] не найдена стартовая площадка около x=-22");
            return;
        }

        var visited = new HashSet<int> { start };
        var queue = new Queue<int>();
        queue.Enqueue(start);

        while (queue.Count > 0)
        {
            int from = queue.Dequeue();
            Deck a = decks[from];
            for (int i = 0; i < decks.Count; i++)
            {
                if (visited.Contains(i)) continue;
                Deck b = decks[i];

                float gap = Mathf.Max(0f, b.minX - a.maxX);
                if (gap > MaxGap) continue;

                float rise = b.top - a.top;
                bool ok = rise <= MaxRise && rise >= -MaxDrop;
                if (!ok) continue;

                visited.Add(i);
                queue.Enqueue(i);
            }
        }

        float reachableMaxX = visited.Select(i => decks[i].maxX).DefaultIfEmpty(-100f).Max();
        var sb = new StringBuilder();
        sb.AppendLine("=== REACHABILITY ===");
        sb.AppendLine(string.Format("поверхностей всего: {0}, достижимо: {1}", decks.Count, visited.Count));
        sb.AppendLine(string.Format("самая правая достижимая точка: x={0:F1}", reachableMaxX));

        var unreachable = decks.Where((d, i) => !visited.Contains(i) && d.maxX > -30f && d.minX < 700f)
            .OrderBy(d => d.minX)
            .Take(25)
            .ToArray();
        if (unreachable.Length == 0)
            sb.AppendLine("недостижимых поверхностей в маршруте нет");
        foreach (Deck d in unreachable)
            sb.AppendLine(string.Format("UNREACHABLE x[{0:F1}..{1:F1}] top={2:F1} {3}", d.minX, d.maxX, d.top, d.name));

        sb.AppendLine(reachableMaxX >= 690f ? "RESULT: финиш достижим" : "RESULT: ФИНИШ НЕДОСТИЖИМ");
        Debug.Log(sb.ToString());
    }
}
