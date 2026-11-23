using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Счётчик побед и вывод статистики забега на экране завершения уровня.
///
/// Специально не трогает <see cref="LevelFlowController"/>: тот уже рисует экран итогов
/// (IMGUI, <c>IsEndScreen</c>), а этот компонент только дописывает свою строку
/// «Монеты: X · Побеждено: Y». Ставится на любой объект сцены (например, на
/// ''LevelFlow'' или на арену) — ссылок не требует.
/// </summary>
public sealed class RunStatsOverlay : MonoBehaviour
{
    [Tooltip("Пересчёт врагов (враги включаются энкаунтерами позже), сек")]
    [SerializeField] private float rescanInterval = 1f;

    [SerializeField] private bool debugKills;

    private readonly HashSet<Health> tracked = new HashSet<Health>();

    private LevelFlowController flow;
    private float nextScan;

    private void Awake()
    {
        flow = FindFirstObjectByType<LevelFlowController>();
    }

    private void Update()
    {
        if (Time.unscaledTime < nextScan)
            return;

        nextScan = Time.unscaledTime + Mathf.Max(0.25f, rescanInterval);
        ScanEnemies();
    }

    private void OnDisable()
    {
        foreach (Health health in tracked)
        {
            if (health != null)
                health.Died -= OnEnemyDied;
        }

        tracked.Clear();
    }

    /// <summary>Подписывается на всех врагов, включая выключенных (их включает энкаунтер).</summary>
    private void ScanEnemies()
    {
        Health[] all = FindObjectsByType<Health>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (Health health in all)
        {
            if (health == null || tracked.Contains(health))
                continue;

            if (!IsEnemy(health))
                continue;

            tracked.Add(health);
            health.Died += OnEnemyDied;
        }
    }

    private static bool IsEnemy(Health health)
    {
        if (health.GetComponentInParent<HamsterMovement>() != null)
            return false;

        return health.GetComponentInParent<HyenaAI>() != null
            || health.GetComponentInParent<HyenaBossController>() != null;
    }

    private void OnEnemyDied()
    {
        RunStats.AddKill();

        if (debugKills)
            Debug.Log("[stats] побеждено: " + RunStats.Kills);
    }

    private void OnGUI()
    {
        if (flow == null)
        {
            flow = FindFirstObjectByType<LevelFlowController>();

            if (flow == null)
                return;
        }

        if (!flow.IsEndScreen)
            return;

        // Строка под экраном итогов: масштабируем от 1080p, чтобы читалось на любом окне.
        float scale = Mathf.Max(1f, Screen.height / 1080f);
        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(26f * scale),
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold
        };

        style.normal.textColor = new Color(1f, 0.92f, 0.6f, 1f);

        var rect = new Rect(0f, Screen.height * 0.62f, Screen.width, 44f * scale);
        GUI.Label(rect, RunStats.Summary(), style);
    }
}
