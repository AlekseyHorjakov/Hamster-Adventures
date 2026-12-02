using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Сортировка персонажа по глубине боевой плоскости (GD-016, §4.4 плана смены жанра).
/// Формула Game Director: <c>sortingOrder = round(−Y × 100)</c> — чем глубже герой стоит
/// на экране (ниже Y — ближе к камере), тем выше порядок отрисовки.
///
/// Работает только в режиме <see cref="MovementMode.DepthLane"/>. В Platformer компонент
/// не трогает ни одного рендерера: <see cref="SortingGroup"/> добавляется на корень
/// персонажа в рантайме при входе в DepthLane и выключается при выходе. Так исходный
/// статический sortingOrder префабов остаётся ровно прежним (сортировка не ломает
/// эталон Зоны I, где порядок задан вручную: например у босса order 10).
///
/// Включение:
/// - герой/героиня: режим берётся из <see cref="HamsterMovement"/> на том же объекте;
/// - враги (у них нет HamsterMovement): контроллер арены вызывает <see cref="SetDepthLaneActive"/>.
/// </summary>
[DisallowMultipleComponent]
public class DepthSorter : MonoBehaviour
{
    [Header("Источник режима")]
    [Tooltip("Если пусто — ищется HamsterMovement на этом объекте. У врагов останется пусто")]
    [SerializeField] private HamsterMovement movement;

    [Tooltip("Ручное включение для персонажей без HamsterMovement (ставит контроллер арены)")]
    [SerializeField] private bool depthLaneActive;

    [Header("Сортировка")]
    [Tooltip("Слой сортировки группы (персонажи проекта живут в Characters)")]
    [SerializeField] private string sortingLayerName = "Characters";

    [Tooltip("Формула GD-016: sortingOrder = round(-Y × orderScale)")]
    [SerializeField] private float orderScale = 100f;

    [Tooltip("Смещение к формуле, если понадобится подвинуть весь слой персонажей")]
    [SerializeField] private int orderOffset;

    private SortingGroup sortingGroup;
    private int defaultOrder;
    private int appliedOrder;
    private bool sortable = true;
    private bool defaultOrderCaptured;

    /// <summary>Сортировка по глубине сейчас активна.</summary>
    public bool DepthLaneActive => IsDepthLaneActive();

    /// <summary>Последний применённый sortingOrder (для диагностики и тестов).</summary>
    public int AppliedSortingOrder => appliedOrder;

    /// <summary>SortingGroup, которым управляет компонент (null в Platformer, если его не было).</summary>
    public SortingGroup Group => sortingGroup;

    private void Awake()
    {
        if (movement == null)
            movement = GetComponent<HamsterMovement>();

        sortable = true;
        CaptureDefaultOrder();
    }

    /// <summary>
    /// Запоминает исходный sortingOrder группы (у босса 10, у остальных 0), чтобы
    /// вернуть его при выходе из DepthLane. Группа может появиться позже Awake —
    /// поэтому захват повторяется, пока не сделан.
    /// </summary>
    private void CaptureDefaultOrder()
    {
        if (sortingGroup == null)
            sortingGroup = GetComponent<SortingGroup>();

        if (sortingGroup == null || defaultOrderCaptured)
            return;

        defaultOrder = sortingGroup.sortingOrder;
        defaultOrderCaptured = true;
    }

    /// <summary>Ручное включение/выключение сортировки по глубине (враги, контроллер арены).</summary>
    public void SetDepthLaneActive(bool active)
    {
        depthLaneActive = active;

        if (!active)
            RestoreOrder();
    }

    /// <summary>Порядок отрисовки для мировой координаты Y по формуле GD-016.</summary>
    public int OrderFor(float worldY)
    {
        return Mathf.RoundToInt(-worldY * orderScale) + orderOffset;
    }

    private bool IsDepthLaneActive()
    {
        if (movement != null)
            return movement.Mode == MovementMode.DepthLane;

        return depthLaneActive;
    }

    private void LateUpdate()
    {
        if (!IsDepthLaneActive())
        {
            RestoreOrder();
            return;
        }

        if (!EnsureGroup())
            return;

        appliedOrder = OrderFor(transform.position.y);
        sortingGroup.sortingOrder = appliedOrder;
    }

    /// <summary>
    /// Создаёт SortingGroup на корне персонажа при первом входе в DepthLane.
    /// Группа нужна, чтобы вложенные Visual/CarryPose/HulkVisual сортировались как один
    /// персонаж, а не разъезжались по формуле. В Platformer группа выключена.
    /// </summary>
    private bool EnsureGroup()
    {
        if (sortingGroup == null)
        {
            if (!sortable)
                return false;

            sortingGroup = GetComponent<SortingGroup>();
            if (sortingGroup == null)
            {
                sortingGroup = gameObject.AddComponent<SortingGroup>();
                defaultOrder = 0;
            }

            if (!string.IsNullOrEmpty(sortingLayerName))
                sortingGroup.sortingLayerName = sortingLayerName;
        }

        sortingGroup.enabled = true;
        return true;
    }

    private void RestoreOrder()
    {
        CaptureDefaultOrder();

        if (sortingGroup == null)
            return;

        // В Platformer группа выключена: рендереры возвращаются к своим прежним
        // sortingOrder из префаба (у босса 10, у героя 0/1 и т. д.).
        sortingGroup.sortingOrder = defaultOrder;
        sortingGroup.enabled = false;
        appliedOrder = defaultOrder;
    }

    private void OnDisable()
    {
        RestoreOrder();
    }
}
