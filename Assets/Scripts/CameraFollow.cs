using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [Header("Targets")]
    [SerializeField] private Transform hamster;
    [SerializeField] private Transform hamsterGirl;

    [Header("Camera Zoom")]
    [SerializeField] private float normalSize = 10f;
    [SerializeField] private float maxSize = 15f;
    [SerializeField] private float zoomPadding = 3f;
    [SerializeField] private float zoomSmoothTime = 0.3f;

    [Header("Level Bounds")]
    [SerializeField] private bool useBounds;
    [SerializeField] private Vector2 boundsMin = new Vector2(-100f, -20f);
    [SerializeField] private Vector2 boundsMax = new Vector2(100f, 40f);
    [SerializeField] private bool useWorldBounds;
    [SerializeField] private bool useMinY;
    [SerializeField] private float minY;
    [SerializeField] private Vector2 worldBoundsMin = new Vector2(-100f, -20f);
    [SerializeField] private Vector2 worldBoundsMax = new Vector2(100f, 40f);
    [Header("Camera Movement")]
    [SerializeField] private float moveSmoothTime = 0.15f;

    [Header("Режим арены (GD-016, GD-020)")]
    [Tooltip("Фиксированный кадр арены вместо следования за героями")]
    [SerializeField] private bool arenaMode;
    [Tooltip("Глубина полосы арены: кадр строится вокруг пола, а не вокруг героев")]
    [SerializeField] private float arenaDepth = 2.7f;
    [Tooltip("Запас по бокам арены, юниты: стена остаётся у края кадра, пустоты за ней нет")]
    [SerializeField] private float arenaSidePadding = 0.6f;
    [Tooltip("Запас над полом арены, чтобы герой не упирался головой в верх кадра")]
    [SerializeField] private float arenaTopPadding = 3.2f;
    [Tooltip("Минимальный размер кадра арены (не даём камере приблизиться сильнее)")]
    [SerializeField] private float arenaMinSize = 4.5f;
    [Tooltip("Скорость перехода камеры в режим арены и обратно, секунды")]
    [SerializeField] private float arenaSmoothTime = 0.25f;

    private float arenaMinX = -11f;
    private float arenaMaxX = 11f;
    private float arenaBaseY;

    [Header("Shake")]
    [Tooltip("Максимальное смещение камеры при тряске, в юнитах")]
    [SerializeField] private float maxShakeOffset = 0.3f;

    private Camera cam;
    private float zoomVelocity;
    private Vector3 moveVelocity;

    // Сглаженная позиция без тряски: тряска добавляется поверх,
    // чтобы не сбивать следование за игроками.
    private Vector3 smoothedPosition;

    private float shakeTime;
    private float shakeDuration;
    private float shakeStrength;

    public float MaxSize => maxSize;

    /// <summary>Камера закреплена на арене (фиксированный кадр).</summary>
    public bool ArenaMode => arenaMode;

    /// <summary>Границы кадра арены: X — края пола, Y — базовая линия и дальний край.</summary>
    public Rect ArenaFrame => new Rect(arenaMinX, arenaBaseY, arenaMaxX - arenaMinX, arenaDepth);

    /// <summary>Размер кадра арены, который выставила камера (для диагностики).</summary>
    public float ArenaSize => cam != null ? cam.orthographicSize : 0f;

    /// <summary>
    /// Включает фиксированный кадр арены: камера смотрит на середину пола,
    /// ширина кадра равна ширине арены (стена остаётся у края, пустоты за ней нет),
    /// оба героя остаются в кадре — при расхождении камера отъезжает, но не за края.
    /// </summary>
    public void SetArenaFrame(float minX, float maxX, float baseY, float depth)
    {
        arenaMinX = minX;
        arenaMaxX = Mathf.Max(minX + 1f, maxX);
        arenaBaseY = baseY;
        arenaDepth = Mathf.Max(0.2f, depth);
        arenaMode = true;
    }

    /// <summary>Снимает фиксированный кадр и возвращает обычное следование за героями.</summary>
    public void ClearArenaMode()
    {
        arenaMode = false;
    }

    /// <summary>Переключает камеру на границы текущей комнаты.</summary>
    public void SetBounds(Vector2 min, Vector2 max)
    {
        useBounds = true;
        useWorldBounds = false;
        boundsMin = min;
        boundsMax = max;
    }

    /// <summary>Не даёт камере уехать под землю, когда герой падает в яму.</summary>
    public void SetMinY(float value)
    {
        useMinY = true;
        minY = value;
    }

    /// <summary>Границы комнаты в мировых координатах с учётом текущего aspect ratio.</summary>
    public void SetWorldBounds(Vector2 min, Vector2 max)
    {
        useBounds = false;
        useWorldBounds = true;
        worldBoundsMin = min;
        worldBoundsMax = max;
    }

    private static CameraFollow instance;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        instance = this;
        smoothedPosition = transform.position;
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    /// <summary>Тряска камеры. strength — 0..1, duration — секунды.</summary>
    public static void Shake(float strength, float duration)
    {
        if (instance == null || duration <= 0f)
            return;

        instance.shakeStrength = Mathf.Max(instance.shakeStrength, Mathf.Clamp01(strength));
        instance.shakeDuration = Mathf.Max(instance.shakeDuration, duration);
        instance.shakeTime = Mathf.Max(instance.shakeTime, duration);
    }

    private void LateUpdate()
    {
        PlayerCombatState hamsterState = hamster != null ? hamster.GetComponent<PlayerCombatState>() : null;
        PlayerCombatState girlState = hamsterGirl != null ? hamsterGirl.GetComponent<PlayerCombatState>() : null;

        bool hasHamster = hamster != null && hamster.gameObject.activeInHierarchy
            && (hamsterState == null || !hamsterState.IsDead);
        bool hasGirl = hamsterGirl != null && hamsterGirl.gameObject.activeInHierarchy
            && (girlState == null || !girlState.IsDead);

        if (!hasHamster && !hasGirl)
            return;

        Vector3 midpoint;
        float distanceX = 0f;
        float distanceY = 0f;

        if (hasHamster && hasGirl)
        {
            midpoint = (hamster.position + hamsterGirl.position) * 0.5f;
            distanceX = Mathf.Abs(hamster.position.x - hamsterGirl.position.x);
            distanceY = Mathf.Abs(hamster.position.y - hamsterGirl.position.y);
        }
        else
        {
            midpoint = hasHamster ? hamster.position : hamsterGirl.position;
        }

        Vector3 targetPosition;
        float targetSize;

        if (arenaMode)
        {
            // Фиксированный кадр арены: середина пола, ширина кадра = ширина арены
            // (стена у края кадра — пустоты за ней нет). Оба героя удерживаются в кадре,
            // но камера не уезжает за края пола.
            targetPosition = new Vector3(
                (arenaMinX + arenaMaxX) * 0.5f,
                arenaBaseY + arenaDepth * 0.5f + arenaTopPadding * 0.4f,
                transform.position.z
            );

            targetSize = ArenaTargetSize(hasHamster, hasGirl);

            smoothedPosition = Vector3.SmoothDamp(
                smoothedPosition,
                targetPosition,
                ref moveVelocity,
                arenaSmoothTime
            );

            cam.orthographicSize = Mathf.SmoothDamp(
                cam.orthographicSize,
                targetSize,
                ref zoomVelocity,
                arenaSmoothTime
            );

            ApplyShakeAndPosition();
            return;
        }

        targetPosition = new Vector3(
            midpoint.x,
            midpoint.y,
            transform.position.z
        );

        smoothedPosition = Vector3.SmoothDamp(
            smoothedPosition,
            targetPosition,
            ref moveVelocity,
            moveSmoothTime
        );

        float requiredHeight = distanceY * 0.5f + zoomPadding;
        float requiredWidth = (distanceX * 0.5f + zoomPadding) / cam.aspect;

        targetSize = Mathf.Clamp(
            Mathf.Max(normalSize, requiredHeight, requiredWidth),
            normalSize,
            maxSize
        );

        cam.orthographicSize = Mathf.SmoothDamp(
            cam.orthographicSize,
            targetSize,
            ref zoomVelocity,
            zoomSmoothTime
        );

        if (useWorldBounds)
        {
            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;
            float minX = worldBoundsMin.x + halfWidth;
            float maxX = worldBoundsMax.x - halfWidth;
            float minY = worldBoundsMin.y + halfHeight;
            float maxY = worldBoundsMax.y - halfHeight;

            smoothedPosition.x = minX <= maxX
                ? Mathf.Clamp(smoothedPosition.x, minX, maxX)
                : (worldBoundsMin.x + worldBoundsMax.x) * 0.5f;
            smoothedPosition.y = minY <= maxY
                ? Mathf.Clamp(smoothedPosition.y, minY, maxY)
                : (worldBoundsMin.y + worldBoundsMax.y) * 0.5f;
        }
        else if (useBounds)
        {
            smoothedPosition.x = Mathf.Clamp(smoothedPosition.x, boundsMin.x, boundsMax.x);
            smoothedPosition.y = Mathf.Clamp(smoothedPosition.y, boundsMin.y, boundsMax.y);
        }

        if (useMinY)
            smoothedPosition.y = Mathf.Max(smoothedPosition.y, minY);

        ApplyShakeAndPosition();
    }

    /// <summary>
    /// Размер кадра арены: ширина арены (+боковые запасы) должна попадать в кадр,
    /// чтобы за стеной не было пустоты. Если герои разошлись — кадр расширяется,
    /// но не больше maxSize.
    /// </summary>
    private float ArenaTargetSize(bool hasHamster, bool hasGirl)
    {
        float width = arenaMaxX - arenaMinX + arenaSidePadding * 2f;
        float aspect = cam.aspect > 0.01f ? cam.aspect : 1f;
        float fitWidthSize = width / (2f * aspect);

        float needed = fitWidthSize;

        if (hasHamster && hasGirl)
        {
            float halfSeparationX = Mathf.Abs(hamster.position.x - hamsterGirl.position.x) * 0.5f;
            float halfSeparationY = Mathf.Abs(hamster.position.y - hamsterGirl.position.y) * 0.5f;

            needed = Mathf.Max(needed, (halfSeparationX + zoomPadding) / aspect);
            needed = Mathf.Max(needed, halfSeparationY + zoomPadding);
        }

        return Mathf.Clamp(needed, arenaMinSize, maxSize);
    }

    private void ApplyShakeAndPosition()
    {
        Vector3 offset = Vector3.zero;

        if (shakeTime > 0f)
        {
            // Тряска живёт на неигровом времени, поэтому видна и во время hitstop.
            shakeTime -= Time.unscaledDeltaTime;
            float progress = shakeDuration > 0f ? Mathf.Clamp01(shakeTime / shakeDuration) : 0f;
            float amplitude = maxShakeOffset * shakeStrength * progress;

            offset = new Vector3(
                Random.Range(-amplitude, amplitude),
                Random.Range(-amplitude, amplitude),
                0f
            );

            if (shakeTime <= 0f)
                shakeStrength = 0f;
        }

        transform.position = smoothedPosition + offset;
    }
}
