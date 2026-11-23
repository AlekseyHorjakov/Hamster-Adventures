using UnityEngine;

/// <summary>
/// Управляет одной боевой встречей: активирует заранее расставленных врагов,
/// поднимает ворота и открывает проход после зачистки.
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

    [Header("Страховка активации")]
    [Tooltip("Активировать бой, когда герой оказался внутри коробки энкаунтера — " +
             "даже если коллайдер-триггер не сработал (не тот слой, забыт IsTrigger, узкий размер)")]
    [SerializeField] private bool activateByBounds = true;

    [Tooltip("Запас вокруг коробки при проверке, юниты")]
    [SerializeField] private float boundsPadding = 1.5f;

    private bool begun;
    private bool cleared;
    private bool warnedMisconfigured;

    public bool IsCleared => cleared;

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

        if (AllEnemiesDefeated())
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

        if (enemies != null)
        {
            foreach (GameObject enemy in enemies)
            {
                if (enemy != null)
                    enemy.SetActive(true);
            }
        }

        SetGates(true);

        if (level != null && room != null)
            level.EnterRoom(room);

        if (level != null)
            level.ShowMessage(encounterName + " — победи всех противников!");
    }

    private void ClearEncounter()
    {
        cleared = true;
        SetGates(false);

        if (level != null)
            level.NotifyEncounterCleared(room, encounterName);
    }

    private bool AllEnemiesDefeated()
    {
        if (enemies == null || enemies.Length == 0)
            return true;

        foreach (GameObject enemy in enemies)
        {
            if (enemy == null || !enemy.activeInHierarchy)
                continue;

            Health health = enemy.GetComponent<Health>();
            if (health != null && health.IsAlive)
                return false;
        }

        return true;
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
