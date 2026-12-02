using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Режим движения героя.
/// Platformer — исходный платформенный режим (Y = высота, работает гравитация).
/// DepthLane — боевая плоскость арены по GD-016: X поперёк экрана, Y — глубина,
/// гравитации нет, прыжок — вертикальный оффсет визуального узла + состояние Airborne,
/// линия глубины при прыжке не меняется.
/// </summary>
public enum MovementMode
{
    Platformer = 0,
    DepthLane = 1
}

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class HamsterMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;

    [Header("Ground Feel")]
    [Tooltip("Ускорение разгона на земле")]
    [SerializeField] private float groundAcceleration = 75f;
    [Tooltip("Торможение при отпускании ввода")]
    [SerializeField] private float groundDeceleration = 100f;
    [Tooltip("Ускорение при попытке развернуться против текущей скорости")]
    [SerializeField] private float turnAcceleration = 130f;

    [Header("Air Movement")]
    [SerializeField] private float airAcceleration = 60f;
    [SerializeField] private float airDeceleration = 70f;
    [Tooltip("Множитель торможения в воздухе без ввода")]
    [SerializeField] private float airStopMultiplier = 0.65f;

    [Header("Controls")]
    [SerializeField] private Key leftKey = Key.A;
    [SerializeField] private Key rightKey = Key.D;
    [Tooltip("Прыжок. GD-017: у P1 Space, у P2 Enter (в asset'е; здесь — fallback без asset'а)")]
    [SerializeField] private Key jumpKey = Key.Space;
    [SerializeField] private Key attackKey = Key.J;
    [Tooltip("Fallback-клавиши глубины, когда PlayerInputReader не назначен (GD-017: W/S)")]
    [SerializeField] private Key depthUpKey = Key.W;
    [SerializeField] private Key depthDownKey = Key.S;

    [Tooltip("Новый ввод из InputActionAsset; если пусто — старые клавиши выше")]
    [SerializeField] private PlayerInputReader input;

    [Header("Jump")]
    [SerializeField] private float jumpForce = 10f;
    [SerializeField] private int maxJumps = 2;
    [Tooltip("Сколько секунд после схода с земли разрешён прыжок")]
    [SerializeField] private float coyoteTime = 0.10f;
    [Tooltip("Сколько секунд нажатие прыжка ждёт возможности сработать")]
    [SerializeField] private float jumpBufferTime = 0.12f;
    [Tooltip("Множитель вертикальной скорости при коротком нажатии")]
    [SerializeField] private float jumpCutMultiplier = 0.52f;
    [Tooltip("Окно, в котором отпускание кнопки обрезает прыжок")]
    [SerializeField] private float jumpCutWindow = 0.14f;

    [Header("Fall Feel")]
    [SerializeField] private float riseGravityMultiplier = 1f;
    [SerializeField] private float fallGravityMultiplier = 1.55f;
    [SerializeField] private float maxFallSpeed = 26f;

    [Header("Landing")]
    [Tooltip("Минимальная скорость падения, после которой сообщаем о приземлении")]
    [SerializeField] private float landingFeedbackThreshold = 2f;

    [Header("Hit Reaction Physics")]
    [Tooltip("Торможение горизонтального отброса на земле")]
    [SerializeField] private float knockbackGroundDeceleration = 35f;
    [Tooltip("Торможение горизонтального отброса в воздухе")]
    [SerializeField] private float knockbackAirDeceleration = 2f;

    [Header("Partner Distance")]
    [SerializeField] private Transform partner;
    [SerializeField] private float maxCameraSize = 15f;
    [SerializeField] private float screenMargin = 4f;

    [Header("Depth Lane (GD-016)")]
    [Tooltip("Platformer — прежнее платформенное поведение (по умолчанию). " +
             "DepthLane — боевая плоскость арены: X поперёк экрана, Y глубина, гравитации нет")]
    [SerializeField] private MovementMode movementMode = MovementMode.Platformer;
    [Tooltip("Y базовой линии пола арены (дальний край плоскости)")]
    [SerializeField] private float depthLaneBaseY = 0f;
    [Tooltip("Глубина арены в юнитах. GD-016: 2.5…3.0")]
    [SerializeField] private float depthLaneDepth = 2.7f;
    [Tooltip("Множитель скорости по глубине относительно moveSpeed (ПРЕДЛОЖЕНИЕ, не согласовано GD)")]
    [SerializeField] private float depthSpeedScale = 0.65f;
    [Tooltip("Ускорение разгона/торможения по глубине")]
    [SerializeField] private float depthAcceleration = 40f;
    [Tooltip("Высота визуального прыжка в юнитах (оффсет визуального узла, GD-016)")]
    [SerializeField] private float depthJumpHeight = 1.6f;
    [Tooltip("Гравитация визуального прыжка, юниты/с²")]
    [SerializeField] private float depthJumpGravity = 26f;
    [Tooltip("Визуальный узел для оффсета прыжка; если пусто — SpriteRenderer")]
    [SerializeField] private Transform visualRoot;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Animator animator;
    private HitReaction hitReaction;
    private Camera mainCamera;

    private float moveInput;
    /// <summary>Ввод по глубине (-1…1). Имеет смысл только в DepthLane.</summary>
    private float depthInput;
    /// <summary>Герой в визуальном прыжке (DepthLane): глубина «заморожена», оффсет растёт.</summary>
    private bool airborne;
    /// <summary>Текущий вертикальный оффсет визуального узла (DepthLane).</summary>
    private float visualOffset;
    /// <summary>Скорость оффсета визуального узла (DepthLane).</summary>
    private float visualVelocity;
    /// <summary>Компонент, который применяет оффсет к визуальному узлу последним по порядку.</summary>
    private DepthLaneVisualOffset visualOffsetApplier;

    private float runtimeSpeedMultiplier = 1f;
    private float runtimeJumpMultiplier = 1f;
    private int jumpsRemaining;
    private bool isGrounded;
    private bool jumpLocked;

    /// <summary>
    /// Коллайдеры, которые прямо сейчас служат опорой (контакт с нормалью вверх).
    /// Нужен, чтобы «потеря опоры» считалась по последнему контакту, а не по первому же
    /// выходу из столкновения: при перекате с пола на мост выход одного коллайдера
    /// не должен ни сбрасывать grounded, ни повторно вызывать Landed.
    /// </summary>
    private readonly List<Collider2D> groundContacts = new List<Collider2D>();
    private float baseGravityScale = 2.5f;

    private float coyoteUntil;
    private float jumpBufferedUntil;
    private float jumpStartedAt;
    private bool jumpCutArmed;
    private bool jumpHeld;
    private bool jumpReleasedThisFrame;
    private float previousVerticalVelocity;
    private int lastDirection = 1;
    private bool wasMoving;

    // Блокировка управления на время удара — её ставит AttackController.
    private bool controlLocked;

    // Нажатие атаки запоминаем здесь, а забирает AttackController.
    private bool attackPressed;

    // Пока true, горизонтальную скорость задаёт удар (рывок), а не ввод.
    private bool externalHorizontalControl;

    // Удержание и отпускание нужны заряженному удару: заряд копится, пока
    // кнопка нажата, а сам удар выполняется на отпускании.
    private bool attackHeld;
    private bool attackReleased;

    private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int IsJumpingHash = Animator.StringToHash("IsJumping");

    public event Action Jumped;
    public event Action<float> Landed;
    public event Action StartedMoving;
    public event Action StoppedMoving;
    public event Action<int> DirectionChanged;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        animator = GetComponent<Animator>();
        hitReaction = GetComponent<HitReaction>();
        mainCamera = Camera.main;

        if (input == null)
            input = GetComponent<PlayerInputReader>();

        if (spriteRenderer == null)
            Debug.LogWarning("[HamsterMovement] SpriteRenderer не найден у " + name +
                             " — разворот персонажа работать не будет");

        baseGravityScale = rb != null && rb.gravityScale > 0.001f ? rb.gravityScale : 2.5f;
        jumpsRemaining = maxJumps;
        LastInputTime = Time.time;

        if (movementMode == MovementMode.DepthLane)
            EnsureVisualOffsetApplier();
    }

    private void Update()
    {
        ReadMovementInput();
        ReadDepthInput();
        ReadJumpInput();
        TryBufferedJump();
        HandleJumpCut();
        UpdateDepthJump();
        ReadAttackInput();
        UpdateAnimation();
        UpdateMotionEvents();

        // Для «особого бездействия»: любой ввод сбрасывает таймер.
        bool anyKey = input != null
            ? input.AnyPressed
            : Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;

        if (anyKey || Mathf.Abs(moveInput) > 0.01f || Mathf.Abs(depthInput) > 0.01f || attackHeld)
            LastInputTime = Time.time;
    }

    private void ReadMovementInput()
    {
        moveInput = 0f;

        if (controlLocked)
            return;

        // Отладочный оверрайд работает независимо от источника ввода:
        // им пользуется RuntimeSceneBootstrap и PlayMode-тесты.
        if (DebugMoveOverride != 0f)
        {
            moveInput = Mathf.Sign(DebugMoveOverride);
        }
        else if (input != null)
        {
            moveInput = Mathf.Clamp(input.Move, -1f, 1f);
        }
        else if (Keyboard.current != null)
        {
            if (Keyboard.current[leftKey].isPressed)
                moveInput = -1f;
            else if (Keyboard.current[rightKey].isPressed)
                moveInput = 1f;
        }

        if (spriteRenderer != null)
        {
            if (moveInput < 0f)
                spriteRenderer.flipX = true;
            else if (moveInput > 0f)
                spriteRenderer.flipX = false;
        }
    }

    /// <summary>
    /// Ввод по глубине (GD-017: W/S и ↑/↓). Читается только в DepthLane —
    /// платформенный режим не должен даже запрашивать вторую ось.
    /// Блокируется вместе с управлением и на время рывка удара (external control).
    /// </summary>
    private void ReadDepthInput()
    {
        depthInput = 0f;

        if (movementMode != MovementMode.DepthLane)
            return;

        if (controlLocked || externalHorizontalControl)
            return;

        if (DebugDepthOverride != 0f)
        {
            depthInput = Mathf.Sign(DebugDepthOverride);
            return;
        }

        if (input != null)
        {
            depthInput = Mathf.Clamp(input.Move2D.y, -1f, 1f);
            return;
        }

        if (Keyboard.current == null)
            return;

        if (Keyboard.current[depthUpKey].isPressed)
            depthInput = 1f;
        else if (Keyboard.current[depthDownKey].isPressed)
            depthInput = -1f;
    }

    private void ReadJumpInput()
    {
        bool jumpPressed = input != null
            ? input.JumpPressed
            : Keyboard.current != null && Keyboard.current[jumpKey].wasPressedThisFrame;

        jumpHeld = input != null
            ? input.JumpHeld
            : Keyboard.current != null && Keyboard.current[jumpKey].isPressed;

        jumpReleasedThisFrame = input != null
            ? input.JumpReleased
            : Keyboard.current != null && Keyboard.current[jumpKey].wasReleasedThisFrame;

        if (jumpPressed && !jumpLocked)
            jumpBufferedUntil = Time.time + jumpBufferTime;
    }

    private void TryBufferedJump()
    {
        if (jumpLocked || Time.time > jumpBufferedUntil || jumpsRemaining <= 0)
            return;

        // DepthLane (GD-016): прыжок — оффсет визуального узла, глубина не меняется,
        // физическое тело остаётся на своей линии, гравитации нет.
        if (movementMode == MovementMode.DepthLane)
        {
            airborne = true;
            isGrounded = false;
            visualVelocity = Mathf.Sqrt(
                2f * Mathf.Max(0.01f, depthJumpGravity) * Mathf.Max(0.01f, depthJumpHeight)
            ) * runtimeJumpMultiplier;

            jumpsRemaining--;
            coyoteUntil = 0f;
            jumpBufferedUntil = 0f;
            jumpStartedAt = Time.time;
            jumpCutArmed = true;
            Jumped?.Invoke();
            return;
        }

        // Не разрешаем прыгать за верхнюю границу области, доступной обоим игрокам.
        if (partner != null &&
            transform.position.y >= partner.position.y + GetMaxVerticalSeparation() * 0.5f)
        {
            return;
        }

        rb.linearVelocity = new Vector2(
            rb.linearVelocity.x,
            jumpForce * runtimeJumpMultiplier
        );

        jumpsRemaining--;
        isGrounded = false;
        coyoteUntil = 0f;
        jumpBufferedUntil = 0f;
        jumpStartedAt = Time.time;
        jumpCutArmed = true;
        Jumped?.Invoke();
    }

    /// <summary>
    /// Интегратор визуального прыжка DepthLane. Живёт в Update: оффсет — презентация,
    /// физическое тело при этом продолжает скользить по линии глубины как обычно.
    /// Приземление возвращает Grounded и сообщает Landed (звук/пыль/камера читают его).
    /// </summary>
    private void UpdateDepthJump()
    {
        if (movementMode != MovementMode.DepthLane)
            return;

        if (!airborne)
        {
            visualOffset = 0f;
            visualVelocity = 0f;
            return;
        }

        visualVelocity -= Mathf.Max(0.01f, depthJumpGravity) * Time.deltaTime;
        visualOffset += visualVelocity * Time.deltaTime;

        if (visualOffset > 0f)
            return;

        float impactSpeed = Mathf.Abs(visualVelocity);
        visualOffset = 0f;
        visualVelocity = 0f;
        airborne = false;
        isGrounded = true;
        jumpsRemaining = maxJumps;
        jumpCutArmed = false;

        if (impactSpeed >= landingFeedbackThreshold)
            Landed?.Invoke(impactSpeed);
    }

    private void HandleJumpCut()
    {
        if (movementMode == MovementMode.DepthLane)
        {
            if (!airborne || !jumpCutArmed || !jumpReleasedThisFrame)
                return;

            if (Time.time - jumpStartedAt > jumpCutWindow)
            {
                jumpCutArmed = false;
                return;
            }

            if (visualVelocity > 0.05f)
                visualVelocity *= jumpCutMultiplier;

            jumpCutArmed = false;
            return;
        }

        if (rb == null)
            return;

        if (rb.linearVelocity.y <= 0.05f)
        {
            jumpCutArmed = false;
            return;
        }

        if (!jumpCutArmed || !jumpReleasedThisFrame)
            return;

        if (Time.time - jumpStartedAt > jumpCutWindow)
        {
            jumpCutArmed = false;
            return;
        }

        rb.linearVelocity = new Vector2(
            rb.linearVelocity.x,
            rb.linearVelocity.y * jumpCutMultiplier
        );
        jumpCutArmed = false;
    }

    private void ReadAttackInput()
    {
        if (input != null)
        {
            attackHeld = input.AttackHeld;

            if (input.AttackPressed)
                attackPressed = true;

            if (input.AttackReleased)
                attackReleased = true;

            return;
        }

        if (Keyboard.current == null)
        {
            attackHeld = false;
            return;
        }

        var attackControl = Keyboard.current[attackKey];

        attackHeld = attackControl.isPressed;

        if (attackControl.wasPressedThisFrame)
            attackPressed = true;

        if (attackControl.wasReleasedThisFrame)
            attackReleased = true;
    }

    /// <summary>Куда смотрит герой: 1 — вправо, -1 — влево.</summary>
    public int Facing => spriteRenderer != null && spriteRenderer.flipX ? -1 : 1;

    /// <summary>Текущий ввод по горизонтали. Только для диагностики.</summary>
    public float MoveInput => moveInput;

    /// <summary>Заблокировано ли управление ударом. Только для диагностики.</summary>
    public bool ControlLocked => controlLocked;

    /// <summary>Стоит ли герой на земле. Только для диагностики.</summary>
    public bool Grounded => isGrounded;

    /// <summary>Визуальный прыжок DepthLane: герой в воздухе, глубина заморожена.</summary>
    public bool Airborne => airborne;

    /// <summary>Текущий оффсет визуального узла по Y в DepthLane (0 в стойке).</summary>
    public float VisualOffset => visualOffset;

    /// <summary>Текущий ввод по глубине (-1…1). Только для диагностики.</summary>
    public float DepthInput => depthInput;

    /// <summary>Текущая координата глубины (Y тела). Только для диагностики.</summary>
    public float DepthPosition => rb != null ? rb.position.y : 0f;

    /// <summary>Включённый режим движения.</summary>
    public MovementMode Mode => movementMode;

    public bool IsRising => movementMode == MovementMode.DepthLane
        ? airborne && visualVelocity > 0.05f
        : rb != null && rb.linearVelocity.y > 0.05f;

    public bool IsFalling => movementMode == MovementMode.DepthLane
        ? airborne && visualVelocity < -0.05f
        : rb != null && rb.linearVelocity.y < -0.05f;

    public float HorizontalSpeed => rb != null ? rb.linearVelocity.x : 0f;

    /// <summary>
    /// Вертикальная скорость. В DepthLane это скорость визуального прыжка,
    /// а не скорость по глубине: презентация (наклон, сквош) читает именно её.
    /// </summary>
    public float VerticalSpeed => movementMode == MovementMode.DepthLane
        ? visualVelocity
        : rb != null ? rb.linearVelocity.y : 0f;

    /// <summary>Отладочное управление движением (0 = обычный ввод).</summary>
    public float DebugMoveOverride;

    /// <summary>Отладочное управление глубиной (0 = обычный ввод). Работает в DepthLane.</summary>
    public float DebugDepthOverride;


    /// <summary>Когда последний раз был хоть какой-то ввод. Нужно особому бездействию.</summary>
    public float LastInputTime { get; private set; }

    /// <summary>Физическое тело — нужно удару для шага вперёд.</summary>
    public Rigidbody2D Body => rb;

    /// <summary>Временные множители скорости и прыжка для суперформы.</summary>
    public void SetRuntimeMovementMultipliers(float speedMultiplier, float jumpMultiplier)
    {
        runtimeSpeedMultiplier = Mathf.Max(0.01f, speedMultiplier);
        runtimeJumpMultiplier = Mathf.Max(0.01f, jumpMultiplier);
    }

    /// <summary>Назначает или сбрасывает напарника для ограничения дистанции.</summary>
    public void SetPartner(Transform partnerTransform)
    {
        partner = partnerTransform;
    }

    /// <summary>Отладочный прыжок (для проверки коллизий в билде).</summary>
    public void DebugJump()
    {
        jumpBufferedUntil = Time.time + 0.25f;
    }

    /// <summary>
    /// Переключает режим движения во время игры (арена переводит героя в DepthLane,
    /// обычные участки — обратно в Platformer). Идемпотентно.
    /// </summary>
    public void SetMovementMode(MovementMode mode)
    {
        if (movementMode == mode)
            return;

        movementMode = mode;
        airborne = false;
        visualVelocity = 0f;
        visualOffset = 0f;
        depthInput = 0f;
        isGrounded = mode == MovementMode.Platformer ? isGrounded : true;

        if (rb != null)
        {
            rb.gravityScale = mode == MovementMode.DepthLane ? 0f : baseGravityScale;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);

            if (mode == MovementMode.DepthLane)
            {
                float minY = depthLaneBaseY;
                float maxY = depthLaneBaseY + Mathf.Max(0.01f, depthLaneDepth);
                rb.position = new Vector2(rb.position.x, Mathf.Clamp(rb.position.y, minY, maxY));
            }
        }

        if (mode == MovementMode.DepthLane)
            EnsureVisualOffsetApplier();
    }

    /// <summary>
    /// Задаёт геометрию полосы глубины (базовая линия пола и глубина арены).
    /// Вызывает контроллер арены/Level Designer при входе на арену.
    /// </summary>
    public void ConfigureDepthLane(float baseY, float depth)
    {
        depthLaneBaseY = baseY;
        depthLaneDepth = Mathf.Max(0.1f, depth);

        if (movementMode != MovementMode.DepthLane || rb == null)
            return;

        rb.position = new Vector2(
            rb.position.x,
            Mathf.Clamp(rb.position.y, depthLaneBaseY, depthLaneBaseY + depthLaneDepth)
        );
    }

    /// <summary>
    /// Создаёт компонент, который применяет оффсет прыжка к визуальному узлу.
    /// Нужен отдельный компонент с высоким порядком выполнения: CharacterMotionVisual
    /// тоже пишет localPosition визуала в LateUpdate (наклон/сквош), и без явного
    /// порядка результат зависел бы от порядка компонентов на объекте.
    /// </summary>
    private void EnsureVisualOffsetApplier()
    {
        if (visualOffsetApplier != null)
            return;

        Transform node = visualRoot != null
            ? visualRoot
            : spriteRenderer != null ? spriteRenderer.transform : null;

        if (node == null)
            return;

        visualOffsetApplier = gameObject.GetComponent<DepthLaneVisualOffset>();
        if (visualOffsetApplier == null)
            visualOffsetApplier = gameObject.AddComponent<DepthLaneVisualOffset>();

        visualOffsetApplier.Bind(this, node);
    }

    public void SetControlLocked(bool locked)
    {
        controlLocked = locked;

        if (locked)
            moveInput = 0f;
    }

    /// <summary>Отдельная блокировка прыжка на время hurt/downed/death.</summary>
    public void SetJumpLocked(bool locked)
    {
        jumpLocked = locked;

        if (locked)
            jumpBufferedUntil = 0f;
    }

    /// <summary>Возвращает true ровно один раз на каждое нажатие атаки.</summary>
    public bool ConsumeAttackPress()
    {
        if (!attackPressed)
            return false;

        attackPressed = false;
        return true;
    }

    /// <summary>Держит ли игрок кнопку атаки прямо сейчас.</summary>
    public bool AttackHeld => attackHeld;

    /// <summary>
    /// Передаёт управление горизонтальной скоростью удару. Пока включено,
    /// скрипт движения не переписывает скорость и не тянет героя к напарнику.
    /// </summary>
    public void SetExternalHorizontalControl(bool enabled)
    {
        externalHorizontalControl = enabled;

        if (enabled)
            moveInput = 0f;
    }

    /// <summary>Возвращает true ровно один раз на каждое отпускание атаки.</summary>
    public bool ConsumeAttackRelease()
    {
        if (!attackReleased)
            return false;

        attackReleased = false;
        return true;
    }

    private void UpdateAnimation()
    {
        if (animator == null)
            return;

        float horizontalSpeed = rb != null ? Mathf.Abs(rb.linearVelocity.x) : 0f;

        // В DepthLane шаг по глубине — тоже движение: иначе анимация ходьбы
        // молчит, пока герой идёт «вглубь» экрана.
        float motionSpeed = horizontalSpeed;
        if (movementMode == MovementMode.DepthLane && rb != null)
            motionSpeed = Mathf.Max(horizontalSpeed, Mathf.Abs(rb.linearVelocity.y));

        bool moving = motionSpeed > 0.15f
                      || Mathf.Abs(moveInput) > 0.01f
                      || Mathf.Abs(depthInput) > 0.01f;

        animator.SetBool(IsMovingHash, moving);
        animator.SetBool(IsGroundedHash, isGrounded);
        animator.SetBool(IsJumpingHash, !isGrounded);
    }

    private void UpdateMotionEvents()
    {
        if (rb == null)
            return;

        float horizontal = rb.linearVelocity.x;

        // StartedMoving/StoppedMoving (шаги, звук) в DepthLane учитывают и глубину;
        // DirectionChanged остаётся событием разворота по X.
        bool moving = Mathf.Abs(horizontal) > 0.2f
                      || (movementMode == MovementMode.DepthLane && Mathf.Abs(rb.linearVelocity.y) > 0.2f);

        if (moving && !wasMoving)
            StartedMoving?.Invoke();
        else if (!moving && wasMoving)
            StoppedMoving?.Invoke();

        wasMoving = moving;

        if (Mathf.Abs(horizontal) > 0.2f)
        {
            int direction = horizontal > 0f ? 1 : -1;
            if (direction != lastDirection)
            {
                lastDirection = direction;
                DirectionChanged?.Invoke(direction);
            }
        }
    }

    private void FixedUpdate()
    {
        if (rb == null)
            return;

        previousVerticalVelocity = rb.linearVelocity.y;

        if (movementMode == MovementMode.DepthLane)
        {
            FixedUpdateDepthLane();
            return;
        }

        // Опора пересчитывается до логики прыжка: grounded не должен залипнуть,
        // если Unity почему-то не прислала OnCollisionExit2D.
        RefreshGroundContacts();

        // Во время рывка горизонтальную скорость задаёт удар: если трогать её
        // здесь, движение первым же кадром обнулит рывок.
        if (!externalHorizontalControl)
            UpdateHorizontalMovement();

        TryStepUp();
        ApplyGravityFeel();
    }

    /// <summary>
    /// Физика боевой плоскости (GD-016). Гравитации нет, опора всегда есть,
    /// Y — глубина и ограничен полосой [depthLaneBaseY, depthLaneBaseY + depthLaneDepth].
    /// Прыжок здесь не трогает тело: он живёт в UpdateDepthJump как оффсет визуала.
    /// </summary>
    private void FixedUpdateDepthLane()
    {
        isGrounded = !airborne;
        rb.gravityScale = 0f;

        if (!externalHorizontalControl)
            UpdateHorizontalMovement();

        UpdateDepthLaneDepthMovement();
    }

    private void UpdateDepthLaneDepthMovement()
    {
        float minY = depthLaneBaseY;
        float maxY = depthLaneBaseY + Mathf.Max(0.01f, depthLaneDepth);

        if (hitReaction != null && hitReaction.IsReacting)
        {
            // Отброс гасим по обеим осям: в DepthLane Y — не высота, а глубина.
            float slowedDepth = Mathf.MoveTowards(
                rb.linearVelocity.y,
                0f,
                knockbackGroundDeceleration * Time.fixedDeltaTime
            );
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, slowedDepth);
        }
        else if (airborne)
        {
            // GD-016: линия глубины при прыжке не меняется.
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
        }
        else
        {
            float targetDepthSpeed = depthInput * moveSpeed * depthSpeedScale * runtimeSpeedMultiplier;
            float newDepthSpeed = Mathf.MoveTowards(
                rb.linearVelocity.y,
                targetDepthSpeed,
                depthAcceleration * Time.fixedDeltaTime
            );
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, newDepthSpeed);
        }

        Vector2 position = rb.position;
        if (position.y < minY || position.y > maxY)
        {
            position.y = Mathf.Clamp(position.y, minY, maxY);
            rb.position = position;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
        }
    }

    private void UpdateHorizontalMovement()
    {
        // Во время hit reaction физикой отброса управляет HitReaction.
        // Не обнуляем её мгновенно, а даём телу погасить скорость.
        if (hitReaction != null && hitReaction.IsReacting)
        {
            float deceleration = isGrounded
                ? knockbackGroundDeceleration
                : knockbackAirDeceleration;
            float slowedSpeed = Mathf.MoveTowards(
                rb.linearVelocity.x,
                0f,
                deceleration * Time.fixedDeltaTime
            );
            rb.linearVelocity = new Vector2(slowedSpeed, rb.linearVelocity.y);
            return;
        }

        float targetSpeed = moveInput * moveSpeed * runtimeSpeedMultiplier;

        if (partner != null && partner.gameObject.activeInHierarchy)
        {
            Vector2 position = rb.position;
            Vector2 partnerPosition = partner.position;

            float maxHorizontalSeparation = GetMaxHorizontalSeparation();
            float maxVerticalSeparation = GetMaxVerticalSeparation();

            float distanceX = position.x - partnerPosition.x;
            float distanceY = position.y - partnerPosition.y;

            bool movingAwayHorizontally =
                (distanceX > 0f && moveInput > 0f) ||
                (distanceX < 0f && moveInput < 0f);

            if (Mathf.Abs(distanceX) >= maxHorizontalSeparation * 0.5f &&
                movingAwayHorizontally)
            {
                targetSpeed = 0f;

                if ((distanceX > 0f && rb.linearVelocity.x > 0f) ||
                    (distanceX < 0f && rb.linearVelocity.x < 0f))
                {
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                }
            }

            bool movingAwayVertically =
                (distanceY > 0f && rb.linearVelocity.y > 0f) ||
                (distanceY < 0f && rb.linearVelocity.y < 0f);

            // В DepthLane Y — глубина, а не высота: вертикальная «дистанция до напарника»
            // здесь не ограничивает движение, иначе герой не смог бы идти по глубине.
            if (movementMode == MovementMode.Platformer &&
                Mathf.Abs(distanceY) >= maxVerticalSeparation * 0.5f &&
                movingAwayVertically)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
            }
        }

        float currentSpeed = rb.linearVelocity.x;
        float acceleration;

        if (isGrounded)
        {
            if (Mathf.Abs(moveInput) < 0.01f)
                acceleration = groundDeceleration;
            else if (Mathf.Abs(currentSpeed) > 0.15f &&
                     Mathf.Sign(currentSpeed) != Mathf.Sign(moveInput))
                acceleration = turnAcceleration;
            else
                acceleration = groundAcceleration;
        }
        else
        {
            acceleration = Mathf.Abs(moveInput) < 0.01f
                ? airDeceleration * airStopMultiplier
                : airAcceleration;
        }

        float newSpeed = Mathf.MoveTowards(
            currentSpeed,
            targetSpeed,
            acceleration * Time.fixedDeltaTime
        );

        rb.linearVelocity = new Vector2(newSpeed, rb.linearVelocity.y);
    }

    /// <summary>
    /// Авто-шаг через низкие уступы (до 0.65): игрок не должен прыгать через
    /// каждую ступеньку на стыке комнат.
    /// </summary>
    private void TryStepUp()
    {
        if (!isGrounded || controlLocked || Mathf.Abs(moveInput) < 0.01f)
            return;

        if (rb.linearVelocity.y > 0.1f)
            return;

        Collider2D own = GetComponent<Collider2D>();
        float feet = own != null ? own.bounds.min.y : rb.position.y - 0.7f;
        float direction = Mathf.Sign(moveInput);
        float frontX = own != null
            ? (direction > 0f ? own.bounds.max.x : own.bounds.min.x)
            : rb.position.x;

        RaycastHit2D[] hits = Physics2D.RaycastAll(new Vector2(frontX + direction * 0.02f, feet + 0.12f),
            Vector2.right * direction, 0.45f, Physics2D.DefaultRaycastLayers);
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null || hit.collider.isTrigger)
                continue;
            if (hit.collider.transform.IsChildOf(transform))
                continue;

            float wallTop = hit.collider.bounds.max.y;
            float stepHeight = wallTop - feet;
            if (stepHeight <= 0.02f || stepHeight > 0.65f)
                continue;

            Vector2 target = new Vector2(rb.position.x + direction * 0.08f, rb.position.y + stepHeight + 0.03f);
            bool blocked = false;
            foreach (Collider2D overlap in Physics2D.OverlapBoxAll(target,
                         new Vector2(own != null ? own.bounds.size.x * 0.8f : 0.7f,
                             own != null ? own.bounds.size.y * 0.8f : 1.2f), 0f, Physics2D.DefaultRaycastLayers))
            {
                if (overlap == null || overlap.isTrigger || overlap.transform.IsChildOf(transform))
                    continue;
                blocked = true;
                break;
            }
            if (blocked)
                continue;

            rb.position = target;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
            return;
        }
    }
    private void ApplyGravityFeel()
    {
        float gravityMultiplier = isGrounded
            ? 1f
            : rb.linearVelocity.y > 0.05f
                ? riseGravityMultiplier
                : fallGravityMultiplier;

        rb.gravityScale = baseGravityScale * Mathf.Max(0.01f, gravityMultiplier);

        if (rb.linearVelocity.y < -maxFallSpeed)
        {
            rb.linearVelocity = new Vector2(
                rb.linearVelocity.x,
                -maxFallSpeed
            );
        }
    }

    private float GetMaxHorizontalSeparation()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera == null || !mainCamera.orthographic)
            return 20f;

        return 2f * Mathf.Max(
            1f,
            maxCameraSize * mainCamera.aspect - screenMargin
        );
    }

    private float GetMaxVerticalSeparation()
    {
        return 2f * Mathf.Max(1f, maxCameraSize - screenMargin);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (movementMode == MovementMode.DepthLane)
            return;

        if (IgnoreEnemyContact(collision))
            return;

        CheckGround(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (movementMode == MovementMode.DepthLane)
            return;

        if (IgnoreEnemyContact(collision))
            return;

        CheckGround(collision);
    }

    /// <summary>
    /// Враги, манекены и предметы с Health не должны быть физической опорой:
    /// иначе герой цепляется за их боковые грани в прыжке. Атаки работают
    /// через OverlapBox хитбокса и от этого игнорирования не страдают.
    /// </summary>
    private bool IgnoreEnemyContact(Collision2D collision)
    {
        if (collision.collider == null)
            return false;

        Health otherHealth = collision.collider.GetComponentInParent<Health>();
        if (otherHealth == null)
            return false;

        // Между двумя игроками физические столкновения сохраняем.
        if (collision.collider.GetComponentInParent<HamsterMovement>() != null)
            return false;

        Collider2D ownCollider = GetComponent<Collider2D>();
        if (ownCollider != null)
            Physics2D.IgnoreCollision(ownCollider, collision.collider, true);

        return true;
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.collider != null)
            groundContacts.Remove(collision.collider);

        // Опора теряется только когда не осталось ни одного контакта с нормалью вверх.
        // Раньше здесь безусловно сбрасывался isGrounded — из-за этого при перекате
        // с пола на мост/соседнюю платформу герой считался «в воздухе» один кадр
        // и получал повторный Landed (двойной звук приземления).
        RefreshGroundContacts();
    }

    private void CheckGround(Collision2D collision)
    {
        if (collision.collider == null)
            return;

        bool hasSupportContact = false;

        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y > 0.5f)
            {
                hasSupportContact = true;
                break;
            }
        }

        // Боковые стенки и потолки опорой не считаются.
        if (!hasSupportContact)
            return;

        if (!groundContacts.Contains(collision.collider))
            groundContacts.Add(collision.collider);

        // Пока герой движется вверх (прыжок), grounded не включаем и Landed не шлём.
        if (rb.linearVelocity.y > 0.1f)
            return;

        if (!isGrounded)
        {
            jumpsRemaining = maxJumps;
            coyoteUntil = Time.time + coyoteTime;
            jumpCutArmed = false;

            float impactSpeed = Mathf.Abs(previousVerticalVelocity);
            if (impactSpeed >= landingFeedbackThreshold)
                Landed?.Invoke(impactSpeed);
        }

        isGrounded = true;
    }

    /// <summary>
    /// Пересчитывает опору по реальным контактам. Вызывается при выходе из столкновения
    /// и раз в физический шаг — страховка от «залипания» в grounded, если Unity не прислала
    /// OnCollisionExit2D (коллайдер отключили, объект убрали).
    /// </summary>
    private void RefreshGroundContacts()
    {
        Collider2D ownCollider = GetComponent<Collider2D>();

        for (int i = groundContacts.Count - 1; i >= 0; i--)
        {
            if (IsSupportLost(groundContacts[i], ownCollider))
                groundContacts.RemoveAt(i);
        }

        if (groundContacts.Count == 0)
            isGrounded = false;
    }

    private static bool IsSupportLost(Collider2D support, Collider2D ownCollider)
    {
        if (support == null || !support.enabled || !support.gameObject.activeInHierarchy)
            return true;

        if (ownCollider == null)
            return false;

        ColliderDistance2D distance = support.Distance(ownCollider);

        if (!distance.isValid)
            return false;

        // distance < 0 — коллайдеры перекрываются (стоим), > 0 — разошлись.
        return distance.distance > 0.05f;
    }
}




