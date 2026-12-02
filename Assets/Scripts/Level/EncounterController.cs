using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Одна волна боя: противники, которые включаются одновременно.
/// Живёт внутри <see cref="EncounterController"/> и сериализуется в сцене.
/// </summary>
[Serializable]
public sealed class EncounterWave
{
    [Tooltip("Противники этой волны (до старта волны объекты выключены)")]
    public GameObject[] enemies;

    [Tooltip("Подпись волны в сообщении (необязательно)")]
    public string label;
}

/// <summary>
/// Управляет одной боевой встречей: активирует заранее расставленных врагов,
/// поднимает ворота и открывает проход после зачистки.
///
/// Поддерживает волны (смена жанра на beat 'em up): противники делятся на 2–3 волны,
/// следующая включается после зачистки предыдущей, ворота открываются только после
/// последней. Старое поведение (один список врагов) сохранено: если волн нет,
/// встреча работает как раньше — одна волна из поля enemies.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public sealed class EncounterController : MonoBehaviour
{
    [SerializeField] private LevelFlowController level;
    [SerializeField] private RoomDefinition room;
    [SerializeField] private GameObject[] enemies;
    [SerializeField] private GameObject[] gates;
    [SerializeField] private string encounterName = "Бой";
    [SerializeField] private bool activateOnStart;

    [Header("Волны (GD-016)")]
    [Tooltip("Бой идёт волнами: следующая включается после зачистки предыдущей")]
    [SerializeField] private bool useWaves;

    [Tooltip("Волны по порядку. Пусто — работает старое поле enemies")]
    [SerializeField] private EncounterWave[] waves;

    [Tooltip("Пауза между последним врагом волны и следующей волной, секунды")]
    [SerializeField] private float waveDelay = 0.8f;

    [Header("Страховка активации")]
    [Tooltip("Активировать бой, когда герой оказался внутри коробки энкаунтера — " +
             "даже если коллайдер-триггер не сработал (не тот слой, забыт IsTrigger, узкий размер)")]
    [SerializeField] private bool activateByBounds = true;

    [Tooltip("Запас вокруг коробки при проверке, юниты")]
    [SerializeField] private float boundsPadding = 1.5f;

    private bool begun;
    private bool cleared;
    private bool warnedMisconfigured;

    /// <summary>Индекс текущей волны (0-based). Для одной волны всегда 0.</summary>
    private int currentWave;

    /// <summary>Когда стартовать следующую волну (0 — сразу).</summary>
    private float nextWaveAt;

    private bool waitingForNextWave;

    public bool IsCleared => cleared;

    /// <summary>Сколько волн в бою (для старого списка врагов — 1).</summary>
    public int WaveCount => HasWaves ? waves.Length : (enemies != null && enemies.Length > 0 ? 1 : 0);

    /// <summary>Номер текущей волны, 0-based.</summary>
    public int CurrentWave => currentWave;

    /// <summary>Текущая волна последняя (после неё ворота открываются).</summary>
    public bool IsLastWave => !HasWaves || currentWave >= waves.Length - 1;

    /// <summary>Бой идёт по волнам.</summary>
    public bool UsesWaves => HasWaves;

    private bool HasWaves => useWaves && waves != null && waves.Length > 0;

    private void Reset()
    {
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        if (box != null)
            box.isTrigger = true;
    }

    private void Start()
    {
        SetGates(false);
        if (activateOnStart)
            BeginEncounter();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null || other.GetComponentInParent<HamsterMovement>() == null)
            return;

        BeginEncounter();
    }

    private void Update()
    {
        if (!begun && !cleared && activateByBounds && HeroInsideBounds())
            BeginEncounter();

        if (!begun || cleared)
            return;

        if (waitingForNextWave)
        {
            if (Time.time < nextWaveAt)
                return;

            waitingForNextWave = false;
            StartWave(currentWave + 1);
            return;
        }

        if (!CurrentWaveDefeated())
            return;

        if (!IsLastWave)
        {
            waitingForNextWave = true;
            nextWaveAt = Time.time + Mathf.Max(0f, waveDelay);
            return;
        }

        ClearEncounter();
    }

    /// <summary>
    /// Проверка «герой внутри коробки» без опоры на OnTriggerEnter2D: если слой
    /// не входит в матрицу коллизий, коллайдер не помечен триггером или коробка
    /// висит выше героя, бой раньше не запускался вообще.
    /// </summary>
    private bool HeroInsideBounds()
    {
        BoxCollider2D box = GetComponent<BoxCollider2D>();

        if (box == null)
            return false;

        if (!warnedMisconfigured && !box.isTrigger)
        {
            warnedMisconfigured = true;
            Debug.LogWarning("[Encounter] " + name + ": коллайдер энкаунтера не помечен IsTrigger " +
                             "(это сплошная стена). Активация идёт по границам — поправь в сцене.", this);
        }

        Vector2 center = box.bounds.center;
        Vector2 size = (Vector2)box.bounds.size + Vector2.one * boundsPadding;
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f);

        foreach (Collider2D hit in hits)
        {
            if (hit != null && hit.GetComponentInParent<HamsterMovement>() != null)
                return true;
        }

        return false;
    }

    public void BeginEncounter()
    {
        if (begun || cleared)
            return;

        begun = true;

        if (HasWaves)
        {
            for (int i = 0; i < waves.Length; i++)
                SetEnemiesActive(waves[i] != null ? waves[i].enemies : null, false);

            currentWave = 0;
            StartWave(0);
        }
        else
        {
            SetEnemiesActive(enemies, true);
        }

        SetGates(true);

        if (level != null && room != null)
            level.EnterRoom(room);

        if (level != null)
            level.ShowMessage(encounterName + " — победи всех противников!");
    }

    /// <summary>Включает волну с указанным индексом и обновляет подпись.</summary>
    private void StartWave(int index)
    {
        if (!HasWaves)
            return;

        currentWave = Mathf.Clamp(index, 0, waves.Length - 1);
        EncounterWave wave = waves[currentWave];
        SetEnemiesActive(wave != null ? wave.enemies : null, true);

        if (level != null && waves.Length > 1)
        {
            string label = wave != null && !string.IsNullOrEmpty(wave.label)
                ? wave.label
                : encounterName;

            level.ShowMessage($"{label} — волна {currentWave + 1}/{waves.Length}");
        }
    }

    private void ClearEncounter()
    {
        cleared = true;
        SetGates(false);

        if (level != null)
            level.NotifyEncounterCleared(room, encounterName);
    }

    /// <summary>Все противники текущей волны повержены (для старого списка — все враги).</summary>
    private bool CurrentWaveDefeated()
    {
        if (!HasWaves)
            return AllDefeated(enemies);

        EncounterWave wave = waves[Mathf.Clamp(currentWave, 0, waves.Length - 1)];
        return AllDefeated(wave != null ? wave.enemies : null);
    }

    private static bool AllDefeated(GameObject[] list)
    {
        if (list == null || list.Length == 0)
            return true;

        foreach (GameObject enemy in list)
        {
            if (enemy == null || !enemy.activeInHierarchy)
                continue;

            Health health = enemy.GetComponent<Health>();
            if (health != null && health.IsAlive)
                return false;
        }

        return true;
    }

    private static void SetEnemiesActive(GameObject[] list, bool active)
    {
        if (list == null)
            return;

        foreach (GameObject enemy in list)
        {
            if (enemy != null)
                enemy.SetActive(active);
        }
    }

    private void SetGates(bool open)
    {
        if (gates == null)
            return;

        foreach (GameObject gate in gates)
        {
            if (gate != null)
                gate.SetActive(open);
        }
    }
}
