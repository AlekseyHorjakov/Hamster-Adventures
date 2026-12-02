using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Трёхфазный босс-гиена. Контракт: <c>_audit/2026-11-22/BOSS_CONTRACT.md</c> (§2-§4).
///
/// Конечный автомат типизирован перечислением <see cref="BossState"/> — состояний не
/// «по строкам», поэтому опечатка в имени состояния не может молча сломать бой.
/// Фазы переключаются по доле здоровья (66% и 33%), состояние — по игровой ситуации.
///
/// Слой игрового боя: только геймплей. Анимации берутся у Animator по именам состояний,
/// визуальные эффекты подключаются ссылками в инспекторе — если префаба VFX нет,
/// босс работает без него (и пишет предупреждение один раз).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Health))]
public class HyenaBossController : MonoBehaviour
{
    /// <summary>Состояния босса.</summary>
    public enum BossState
    {
        Idle,
        Chase,
        Attack,
        JumpAttack,
        PhaseTransition,
        SuperAttack,
        Dead
    }

    // --- События для звука и VFX (контракт §4) ------------------------------

    /// <summary>Сменилась фаза: 1, 2 или 3.</summary>
    public event Action<int> BossPhaseChanged;

    /// <summary>Начат суперудар: X точки падения.</summary>
    public event Action<Vector2> BossSuperStarted;

    /// <summary>Босс приземлился после суперудара.</summary>
    public event Action<Vector2> BossSuperLanded;

    /// <summary>Босс получил урон (после проверки неуязвимости и i-frames).</summary>
    public event Action<float> BossDamaged;

    public event Action BossDied;

    // --- Здоровье и фазы ----------------------------------------------------

    [Header("Здоровье и фазы")]
    [Tooltip("Порог фазы 2 как доля HP: 0.66 от 140 = 92.4")]
    [SerializeField] private float phase2Threshold = 0.66f;

    [Tooltip("Порог фазы 3 как доля HP: 0.33 от 140 = 46.2")]
    [SerializeField] private float phase3Threshold = 0.33f;

    [Tooltip("Неуязвимость при смене фазы, секунды")]
    [SerializeField] private float phaseTransitionImmunity = 1f;

    [Tooltip("Длительность анимации перехода фазы, секунды")]
    [SerializeField] private float phaseTransitionDuration = 0.9f;

    [Header("Фаза 2: визуал и скорость")]
    [SerializeField] private float phase2Scale = 1.25f;
    [SerializeField] private float phase3Scale = 1.25f;

    [Tooltip("Прибавка к скорости в фазе 2: 0.2 = +20%")]
    [SerializeField] private float phase2SpeedBonus = 0.2f;

    [SerializeField] private float phase3SpeedBonus = 0.35f;

    [Tooltip("Цвет пульсации в фазе 2-3")]
    [SerializeField] private Color rageTint = new Color(1f, 0.25f, 0.2f, 1f);

    [SerializeField] private float ragePulseSpeed = 2.6f;

    [Tooltip("Сколько секунд после удара не перекрывать вспышку урона пульсацией")]
    [SerializeField] private float ragePulseHitPause = 0.12f;

    // --- Движение -----------------------------------------------------------

    [Header("Движение")]
    [SerializeField] private float chaseSpeed = 3.4f;
    [SerializeField] private float turnDeadzone = 0.25f;
    [SerializeField] private float arenaMinX = 612f;
    [SerializeField] private float arenaMaxX = 660f;
    [SerializeField] private float groundCheckDistance = 0.4f;

    [Tooltip("Точка опоры для проверки пола. Если пусто — низ BoxCollider2D.")]
    [SerializeField] private Transform footPoint;

    [Header("Глубина (GD-016)")]
    [Tooltip("Боевая плоскость арены: босс сначала выравнивает линию глубины, потом подходит и бьёт")]
    [SerializeField] private bool depthLaneEnabled;
    [Tooltip("Допуск боевой линии по глубине, юниты")]
    [SerializeField] private float depthLineTolerance = DepthLaneNavigator.DefaultTolerance;
    [Tooltip("Базовая линия пола арены (дальний край)")]
    [SerializeField] private float depthBaseY;
    [Tooltip("Глубина полосы арены, юниты (GD-016: 2.5…3.0)")]
    [SerializeField] private float depthRange = 2.7f;
    [Tooltip("Множитель скорости по глубине относительно скорости погони (GD-021: 0.65)")]
    [SerializeField] private float depthSpeedScale = 0.65f;

    // --- Обычная атака ------------------------------------------------------

    [Header("Укус")]
    [SerializeField] private float attackRange = 2.8f;
    [SerializeField] private float attackWindup = 0.22f;
    [SerializeField] private float attackActive = 0.18f;
    [SerializeField] private float attackRecovery = 0.3f;
    [SerializeField] private float attackCooldown = 1.1f;

    [Tooltip("Готовый ассет удара. Если пусто — параметры собираются из полей ниже.")]
    [SerializeField] private HitData attackHit;

    [SerializeField] private float attackDamage = 12f;
    [SerializeField] private Vector2 attackHitboxSize = new Vector2(3.4f, 2.2f);
    [SerializeField] private Vector2 attackHitboxOffset = new Vector2(1.8f, 1.2f);
    [SerializeField] private float attackKnockback = 9f;
    [SerializeField] private float attackHitStop = 0.07f;
    [SerializeField] private float attackHitStun = 0.32f;

    // --- Прыжковая атака (фаза 2+) -----------------------------------------

    [Header("Прыжковая атака")]
    [SerializeField] private bool jumpAttackEnabled = true;
    [SerializeField] private float jumpMinDistance = 4.5f;
    [SerializeField] private float jumpHorizontalSpeed = 9f;
    [SerializeField] private float jumpUpSpeed = 12.5f;
    [SerializeField] private float jumpAttackCooldown = 3.2f;
    [SerializeField] private float jumpHitWindow = 0.35f;

    // --- Суперудар (фаза 3) -------------------------------------------------

    [Header("Суперудар фазы 3")]
    [Tooltip("Высота, на которую босс уходит за пределы экрана")]
    [SerializeField] private float superRiseHeight = 28f;

    [SerializeField] private float superRiseSpeed = 22f;
    [SerializeField] private float superFallSpeed = 46f;
    [SerializeField] private float superMarkerShrinkTime = 1.6f;
    [SerializeField] private float superMarkerEndScale = 0.25f;
    [SerializeField] private float superDamageRadius = 4f;
    [SerializeField] private float superDamage = 26f;
    [SerializeField] private float superKnockback = 7f;
    [SerializeField] private float superHitStun = 0.5f;
    [SerializeField] private float superCooldown = 9f;
    [SerializeField] private float superFirstDelay = 1.2f;

    [Tooltip("Кого задевает удар по площади. По умолчанию слой Players (8).")]
    [SerializeField] private LayerMask superDamageMask = 8;

    [Tooltip("Границы точки падения внутри боевой зоны арены (контракт §3)")]
    [SerializeField] private float fallMinX = 620f;

    [SerializeField] private float fallMaxX = 650f;
    [SerializeField] private float fallY = 0f;

    // --- Ссылки на сцену и ассеты ------------------------------------------

    [Header("Ссылки")]
    [SerializeField] private Health health;
    [SerializeField] private Hitbox hitbox;
    [SerializeField] private Animator animator;
    [SerializeField] private Transform visual;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("VFX (необязательно)")]
    [Tooltip("VFX_BossPhaseFlash — вспышка при смене фазы")]
    [SerializeField] private GameObject phaseFlashPrefab;

    [Tooltip("VFX_BossGroundMarker — маркер точки падения суперудара")]
    [SerializeField] private GameObject groundMarkerPrefab;

    [Tooltip("VFX_BossMeteorImpact — удар босса о землю")]
    [SerializeField] private GameObject meteorImpactPrefab;

    [Header("Камера")]
    [SerializeField] private float superShakeStrength = 0.45f;
    [SerializeField] private float superShakeDuration = 0.4f;

    [Header("Отладка")]
    [SerializeField] private bool logStates;

    // --- Имена состояний аниматора (контракт §2) ----------------------------

    private const string StatePrefix = "Boss_P";
    private const string DeathStateName = "Boss_Death";
    private const string SuperAttackStateName = "Boss_P3_SuperAttack";

    /// <summary>Длительность бленда при смене состояния: 60 мс вместо жёсткого среза.</summary>
    private const float StateBlendTime = 0.06f;

    // --- Состояние ----------------------------------------------------------

    private Rigidbody2D body;
    private Collider2D bodyCollider;
    private HitReaction reaction;

    private HamsterMovement[] heroes;
    private HamsterMovement aggroTarget;

    private float nextAttackAt;
    private float nextJumpAt;
    private float nextSuperAt;
    private float lastDamagedAt = -99f;
    private int facing = 1;
    private bool busy;
    private Vector3 baseVisualScale = Vector3.one;
    private bool warnedMissingVfx;

    /// <summary>Текущее состояние автомата.</summary>
    public BossState State { get; private set; } = BossState.Idle;

    /// <summary>Текущая фаза: 1, 2 или 3.</summary>
    public int Phase { get; private set; } = 1;

    /// <summary>Доля здоровья 0..1.</summary>
    public float HealthFraction => health != null && health.Max > 0f ? health.Current / health.Max : 0f;

    // --- Жизненный цикл -----------------------------------------------------

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        reaction = GetComponent<HitReaction>();

        if (health == null)
            health = GetComponent<Health>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (visual == null && spriteRenderer != null)
            visual = spriteRenderer.transform;

        if (hitbox == null)
            hitbox = GetComponentInChildren<Hitbox>(true);

        if (footPoint == null)
        {
            Transform found = transform.Find("FootPoint");
            if (found != null)
                footPoint = found;
        }

        // Гравитация должна быть включена: босс ходит по полу и падает после прыжка.
        if (body != null && body.gravityScale <= 0.01f)
            body.gravityScale = 3f;

        if (visual != null)
            baseVisualScale = visual.localScale;

        EnsureAttackHit();
    }

    private void OnEnable()
    {
        if (health == null)
            health = GetComponent<Health>();

        if (health != null)
        {
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }
    }

    private void OnDisable()
    {
        if (health != null)
        {
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
        }
    }

    private void Start()
    {
        heroes = FindObjectsByType<HamsterMovement>(FindObjectsInactive.Exclude);
        SetState(BossState.Idle);
        PlayState(StateName("Idle"));

        if (Phase >= 3)
            nextSuperAt = Time.time + superFirstDelay;
    }

    private void FixedUpdate()
    {
        if (State == BossState.Dead)
            return;

        ClampToArena();

        if (depthLaneEnabled)
            ApplyDepthLaneBounds();

        if (busy || State == BossState.Attack || State == BossState.JumpAttack ||
            State == BossState.PhaseTransition || State == BossState.SuperAttack)
        {
            StopHorizontal();
            return;
        }

        HamsterMovement target = FindTarget();

        if (target == null)
        {
            StopHorizontal();
            SetState(BossState.Idle);
            PlayState(StateName("Idle"));
            return;
        }

        float dx = target.transform.position.x - transform.position.x;
        float distance = Mathf.Abs(dx);

        if (distance > turnDeadzone)
            Face(Mathf.Sign(dx));

        // Боевая плоскость арены (GD-016): сначала выравнивание линии глубины,
        // затем подход по X и атаки — иначе удар уходит мимо цели.
        if (depthLaneEnabled)
        {
            float align = DepthLaneNavigator.AlignDirection(
                transform.position.y, target.transform.position.y, depthLineTolerance);

            if (align != 0f)
            {
                StopHorizontal();
                body.linearVelocity = new Vector2(0f, align * CurrentSpeed * depthSpeedScale);
                SetState(BossState.Chase);
                PlayState(StateName("Run"));
                return;
            }
        }

        if (Phase >= 3 && Time.time >= nextSuperAt && distance <= attackRange * 3f)
        {
            StartCoroutine(SuperAttackRoutine());
            return;
        }

        if (distance <= attackRange)
        {
            StopHorizontal();
            PlayState(StateName("Idle"));

            if (Time.time >= nextAttackAt)
                StartCoroutine(AttackRoutine(target));

            return;
        }

        if (jumpAttackEnabled && Phase >= 2 && distance >= jumpMinDistance &&
            Time.time >= nextJumpAt && (depthLaneEnabled || HasGroundAhead(facing)))
        {
            StartCoroutine(JumpAttackRoutine(target));
            return;
        }

        SetState(BossState.Chase);

        if (!Move(facing, CurrentSpeed))
            PlayState(StateName("Idle"));
    }

    private void LateUpdate()
    {
        ApplyPhaseScale();
        ApplyRagePulse();
    }

    // --- Свойства и хелперы -------------------------------------------------

    private float CurrentSpeed
    {
        get
        {
            float bonus = Phase >= 3 ? phase3SpeedBonus : Phase >= 2 ? phase2SpeedBonus : 0f;
            return chaseSpeed * (1f + bonus);
        }
    }

    private void SetState(BossState next)
    {
        if (State == next)
            return;

        State = next;

        if (logStates)
            Debug.Log($"[boss] state -> {next} (phase {Phase})", this);
    }

    private string StateName(string kind)
    {
        return StatePrefix + Phase + "_" + kind;
    }

    private void PlayState(string stateName, bool restart = false)
    {
        if (animator == null || animator.runtimeAnimatorController == null ||
            string.IsNullOrEmpty(stateName))
            return;

        if (!restart && animator.GetCurrentAnimatorStateInfo(0).IsName(stateName))
            return;

        // Опечатка в имени состояния не должна молча замораживать босса:
        // Animator.Play с несуществующим состоянием просто ничего не делает.
        if (!HasAnimatorState(stateName))
            return;

        int stateHash = Animator.StringToHash(stateName);

        // Повтор того же клипа (Hit при новом попадании, Death) обязан начаться с 1-го кадра:
        // CrossFadeInFixedTime в тот же клип клип не перезапускает.
        if (restart && animator.GetCurrentAnimatorStateInfo(0).IsName(stateName))
        {
            animator.Play(stateHash, 0, 0f);
            return;
        }

        // Плавный вход вместо жёсткого среза: 60 мс бленда (просьба Animation & VFX).
        animator.CrossFadeInFixedTime(stateHash, StateBlendTime, 0);
    }

    private bool HasAnimatorState(string stateName)
    {
        if (animator.HasState(0, Animator.StringToHash(stateName)))
            return true;

        Debug.LogError($"[boss] состояния '{stateName}' нет в контроллере " +
                       $"'{animator.runtimeAnimatorController.name}' у {name} — фаза {Phase}, " +
                       $"состояние {State}", this);
        return false;
    }

    private void StopHorizontal()
    {
        if (body == null || !body.simulated)
            return;

        body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
    }

    private bool Move(float direction, float speed)
    {
        if (body == null)
            return false;

        // На арене пол — плоскость без обрывов (GD-016), проверка края не нужна.
        if (!depthLaneEnabled && !HasGroundAhead(direction))
        {
            StopHorizontal();
            return false;
        }

        body.linearVelocity = new Vector2(direction * speed, body.linearVelocity.y);
        PlayState(StateName("Run"));
        return true;
    }

    private void Face(float direction)
    {
        if (Mathf.Abs(direction) < 0.01f)
            return;

        facing = direction > 0f ? 1 : -1;

        if (spriteRenderer != null)
            spriteRenderer.flipX = facing < 0;
    }

    private void ClampToArena()
    {
        if (body == null || !body.simulated)
            return;

        Vector2 position = body.position;
        float clampedX = Mathf.Clamp(position.x, arenaMinX, arenaMaxX);

        if (!Mathf.Approximately(clampedX, position.x))
            body.position = new Vector2(clampedX, position.y);
    }

    /// <summary>
    /// Включает боевую плоскость арены (GD-016) для босса: полоса глубины вместо гравитации,
    /// сначала выравнивание линии с целью, затем подход и удар только по линии.
    /// Вызывает контроллер арены при старте боя.
    /// </summary>
    public void SetDepthLane(bool active, float baseY, float depth)
    {
        depthLaneEnabled = active;
        depthBaseY = baseY;
        depthRange = Mathf.Max(0.1f, depth);

        if (body != null && active)
        {
            body.gravityScale = 0f;
            Vector2 position = body.position;
            position.y = DepthLaneNavigator.ClampDepth(position.y, depthBaseY, depthRange);
            body.position = position;
            body.linearVelocity = new Vector2(body.linearVelocity.x, 0f);
        }

        if (hitbox != null)
            hitbox.SetDepthFilterEnabled(active);
    }

    /// <summary>Боевая плоскость арены включена.</summary>
    public bool DepthLaneEnabled => depthLaneEnabled;

    /// <summary>Цель стоит на линии глубины босса.</summary>
    public bool IsOnBattleLine(Transform target)
    {
        if (target == null)
            return false;

        return DepthLaneNavigator.IsOnLine(
            transform.position.y, target.transform.position.y, depthLineTolerance);
    }

    /// <summary>Держит босса в полосе глубины арены и без гравитации (GD-016).</summary>
    private void ApplyDepthLaneBounds()
    {
        if (body == null || !body.simulated)
            return;

        body.gravityScale = 0f;

        Vector2 position = body.position;
        float clamped = DepthLaneNavigator.ClampDepth(position.y, depthBaseY, depthRange);
        if (!Mathf.Approximately(clamped, position.y))
        {
            body.position = new Vector2(position.x, clamped);
            body.linearVelocity = new Vector2(body.linearVelocity.x, 0f);
        }
    }

    private Vector2 GroundProbeOrigin()
    {
        if (footPoint != null)
            return footPoint.position;

        if (bodyCollider != null)
            return new Vector2(bodyCollider.bounds.center.x, bodyCollider.bounds.min.y + 0.05f);

        return transform.position;
    }

    /// <summary>Есть ли пол впереди: босс не должен шагать с платформы.</summary>
    private bool HasGroundAhead(float direction)
    {
        Vector2 origin = GroundProbeOrigin();
        origin.x += direction * 0.6f;

        RaycastHit2D[] hits = Physics2D.RaycastAll(origin, Vector2.down, groundCheckDistance + 0.4f);

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null)
                continue;

            if (hit.collider.transform.IsChildOf(transform))
                continue;

            // Герои не считаются полом.
            if (hit.collider.GetComponentInParent<Health>() != null)
                continue;

            return true;
        }

        return false;
    }

    private bool IsGrounded()
    {
        Vector2 origin = GroundProbeOrigin();
        RaycastHit2D[] hits = Physics2D.RaycastAll(origin, Vector2.down, groundCheckDistance);

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null || hit.collider.transform.IsChildOf(transform))
                continue;

            if (hit.collider.GetComponentInParent<Health>() != null)
                continue;

            return true;
        }

        return false;
    }

    private HamsterMovement FindTarget()
    {
        if (heroes == null || heroes.Length == 0)
            heroes = FindObjectsByType<HamsterMovement>(FindObjectsInactive.Exclude);

        if (aggroTarget != null)
        {
            Health targetHealth = aggroTarget.GetComponent<Health>();

            if (targetHealth != null && targetHealth.IsAlive)
                return aggroTarget;

            aggroTarget = null;
        }

        HamsterMovement nearest = null;
        float nearestDistance = float.MaxValue;

        foreach (HamsterMovement hero in heroes)
        {
            if (hero == null)
                continue;

            Health heroHealth = hero.GetComponent<Health>();

            if (heroHealth != null && !heroHealth.IsAlive)
                continue;

            float distance = Mathf.Abs(hero.transform.position.x - transform.position.x);

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = hero;
            }
        }

        aggroTarget = nearest;
        return nearest;
    }

    // --- Обычная атака ------------------------------------------------------

    private IEnumerator AttackRoutine(HamsterMovement target)
    {
        busy = true;
        SetState(BossState.Attack);
        StopHorizontal();

        if (target != null)
            Face(Mathf.Sign(target.transform.position.x - transform.position.x));

        PlayState(StateName("Attack"), true);

        yield return new WaitForSeconds(attackWindup);

        if (State != BossState.Dead && hitbox != null)
            hitbox.Activate(EnsureAttackHit(), facing);

        yield return new WaitForSeconds(attackActive);

        if (hitbox != null)
            hitbox.Deactivate();

        yield return new WaitForSeconds(attackRecovery);

        nextAttackAt = Time.time + attackCooldown;
        busy = false;

        if (State != BossState.Dead)
        {
            SetState(BossState.Chase);
            PlayState(StateName("Idle"));
        }
    }

    private IEnumerator JumpAttackRoutine(HamsterMovement target)
    {
        busy = true;
        SetState(BossState.JumpAttack);
        nextJumpAt = Time.time + jumpAttackCooldown;
        PlayState(StateName("Jump"), true);

        float direction = target != null
            ? Mathf.Sign(target.transform.position.x - transform.position.x)
            : facing;

        Face(direction);

        if (body != null)
            body.linearVelocity = new Vector2(direction * jumpHorizontalSpeed, jumpUpSpeed);

        // Набор высоты.
        float riseTimer = 0f;
        while (riseTimer < 1.2f && body != null && body.linearVelocity.y > 0.1f)
        {
            riseTimer += Time.deltaTime;
            yield return null;
        }

        // Окно удара в полёте: хитбокс активен до приземления.
        if (hitbox != null && State != BossState.Dead)
            hitbox.Activate(EnsureAttackHit(), facing);

        float hitTimer = 0f;
        while (hitTimer < jumpHitWindow && !IsGrounded() && State != BossState.Dead)
        {
            hitTimer += Time.deltaTime;
            yield return null;
        }

        if (hitbox != null)
            hitbox.Deactivate();

        // Ждём приземления, чтобы не застрять в состоянии прыжка.
        float landTimer = 0f;
        while (landTimer < 2f && !IsGrounded() && State != BossState.Dead)
        {
            landTimer += Time.deltaTime;
            yield return null;
        }

        busy = false;

        if (State != BossState.Dead)
        {
            SetState(BossState.Chase);
            PlayState(StateName("Idle"));
        }
    }

    // --- Фазы ---------------------------------------------------------------

    private void OnDamaged(DamageInfo info)
    {
        lastDamagedAt = Time.time;

        if (BossDamaged != null)
            BossDamaged(info.amount);

        if (State == BossState.Dead)
            return;

        PlayState(StateName("Hit"), true);

        int expected = PhaseForHealth(HealthFraction);

        if (expected > Phase && State != BossState.PhaseTransition &&
            State != BossState.SuperAttack)
        {
            StartCoroutine(PhaseTransitionRoutine(expected));
        }
    }

    private int PhaseForHealth(float fraction)
    {
        if (fraction <= phase3Threshold)
            return 3;

        if (fraction <= phase2Threshold)
            return 2;

        return 1;
    }

    private IEnumerator PhaseTransitionRoutine(int nextPhase)
    {
        busy = true;
        SetState(BossState.PhaseTransition);
        StopHorizontal();

        if (hitbox != null)
            hitbox.Deactivate();

        if (body != null)
            body.linearVelocity = Vector2.zero;

        // Неуязвимость на время перехода (контракт §3: 1.0 с).
        if (health != null)
            health.SetDamageImmune(true);

        SpawnVfx(phaseFlashPrefab, transform.position, "phaseFlash");

        Phase = nextPhase;

        if (BossPhaseChanged != null)
            BossPhaseChanged(nextPhase);

        PlayState(StateName("Idle"), true);

        yield return new WaitForSeconds(phaseTransitionDuration);

        if (health != null && State != BossState.Dead)
            health.SetDamageImmune(false);

        // Страховка: время неуязвимости выдерживаем ровно по контракту,
        // даже если анимация перехода оказалась короче.
        float wait = phaseTransitionImmunity - phaseTransitionDuration;

        if (wait > 0f)
            yield return new WaitForSeconds(wait);

        if (health != null && State != BossState.Dead)
            health.SetDamageImmune(false);

        if (nextPhase >= 3)
            nextSuperAt = Time.time + superFirstDelay;

        nextAttackAt = Time.time + 0.4f;
        busy = false;

        if (State != BossState.Dead)
        {
            SetState(BossState.Chase);
            PlayState(StateName("Idle"));
        }
    }

    private void ApplyPhaseScale()
    {
        if (visual == null)
            return;

        float scale = Phase >= 3 ? phase3Scale : Phase >= 2 ? phase2Scale : 1f;
        Vector3 target = baseVisualScale * scale;

        if ((visual.localScale - target).sqrMagnitude > 0.0001f)
            visual.localScale = target;
    }

    private void ApplyRagePulse()
    {
        if (spriteRenderer == null || Phase < 2)
            return;

        // Пока HitReaction проигрывает реакцию на удар, цвет ему не перебиваем.
        if (reaction != null && reaction.IsReacting)
            return;

        // Даём вспышке урона от HitReaction отыграть, потом возвращаем пульс.
        if (Time.time - lastDamagedAt < ragePulseHitPause)
            return;

        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * ragePulseSpeed);
        Color tint = Color.white;
        tint.g = Mathf.Lerp(1f, rageTint.g, pulse);
        tint.b = Mathf.Lerp(1f, rageTint.b, pulse);
        tint.a = spriteRenderer.color.a;

        spriteRenderer.color = tint;
    }

    // --- Суперудар фазы 3 ---------------------------------------------------

    private IEnumerator SuperAttackRoutine()
    {
        busy = true;
        SetState(BossState.SuperAttack);
        StopHorizontal();

        if (hitbox != null)
            hitbox.Deactivate();

        // 1. Точка падения: под ближайшим живым героем, но всегда внутри арены.
        float targetX = Mathf.Clamp(transform.position.x, fallMinX, fallMaxX);
        HamsterMovement target = FindTarget();

        if (target != null)
            targetX = Mathf.Clamp(target.transform.position.x, fallMinX, fallMaxX);

        Vector2 landing = new Vector2(targetX, fallY);

        if (BossSuperStarted != null)
            BossSuperStarted(landing);

        PlayState(SuperAttackStateName, true);

        // 2. Уход за верхнюю границу экрана: физику выключаем, чтобы босс
        //    не зацепился за платформы и не сбил тайминг.
        if (bodyCollider != null)
            bodyCollider.enabled = false;

        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
        }

        Vector2 startPosition = transform.position;
        float riseDistance = Mathf.Max(0f, superRiseHeight - startPosition.y);
        float riseTime = superRiseSpeed > 0.01f ? riseDistance / superRiseSpeed : 0f;
        float riseTimer = 0f;

        while (riseTimer < riseTime)
        {
            riseTimer += Time.deltaTime;
            float t = Mathf.Clamp01(riseTimer / Mathf.Max(0.01f, riseTime));
            transform.position = new Vector2(startPosition.x, Mathf.Lerp(startPosition.y, superRiseHeight, t));
            yield return null;
        }

        transform.position = new Vector2(startPosition.x, superRiseHeight);

        // 3. Маркер на земле сжимается 1.6 с — единственный видимый признак босса.
        GameObject marker = SpawnVfx(groundMarkerPrefab, landing, "groundMarker");
        Vector3 markerStart = marker != null ? marker.transform.localScale : Vector3.one;

        float shrinkTimer = 0f;

        while (shrinkTimer < superMarkerShrinkTime)
        {
            shrinkTimer += Time.deltaTime;
            float t = Mathf.Clamp01(shrinkTimer / Mathf.Max(0.01f, superMarkerShrinkTime));

            if (marker != null)
                marker.transform.localScale = Vector3.Lerp(markerStart, markerStart * superMarkerEndScale, t);

            yield return null;
        }

        // 4. Падение в точку маркера.
        Vector2 fallStart = transform.position;
        float fallDistance = Mathf.Max(0.01f, fallStart.y - landing.y);
        float fallTime = superFallSpeed > 0.01f ? fallDistance / superFallSpeed : 0.1f;
        float fallTimer = 0f;

        while (fallTimer < fallTime)
        {
            fallTimer += Time.deltaTime;
            float t = Mathf.Clamp01(fallTimer / Mathf.Max(0.01f, fallTime));
            transform.position = Vector2.Lerp(fallStart, landing, t);
            yield return null;
        }

        transform.position = landing;

        if (marker != null)
            Destroy(marker);

        // 5. Удар о землю: VFX, тряска, урон по площади R = 4.0.
        if (body != null)
            body.simulated = true;

        if (bodyCollider != null)
            bodyCollider.enabled = true;

        SpawnVfx(meteorImpactPrefab, landing, "meteorImpact");

        if (superShakeStrength > 0f && superShakeDuration > 0f)
            CameraFollow.Shake(superShakeStrength, superShakeDuration);

        ApplySuperAreaDamage(landing);

        if (BossSuperLanded != null)
            BossSuperLanded(landing);

        if (State == BossState.Dead)
            yield break;

        nextSuperAt = Time.time + superCooldown;
        nextAttackAt = Time.time + attackCooldown;
        busy = false;
        SetState(BossState.Chase);
        PlayState(StateName("Idle"));
    }

    private void ApplySuperAreaDamage(Vector2 point)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(point, superDamageRadius, superDamageMask);
        var processed = new HashSet<Health>();

        foreach (Collider2D collider in hits)
        {
            if (collider == null)
                continue;

            Health targetHealth = collider.GetComponentInParent<Health>();

            if (targetHealth == null || !targetHealth.IsAlive)
                continue;

            if (targetHealth.transform.IsChildOf(transform))
                continue;

            if (!processed.Add(targetHealth))
                continue;

            Vector2 targetPosition = targetHealth.transform.position;

            targetHealth.TakeDamage(new DamageInfo
            {
                amount = superDamage,
                hitPoint = collider.ClosestPoint(point),
                knockback = new Vector2(Mathf.Sign(targetPosition.x - point.x) * superKnockback, 0f),
                hitStop = 0.08f,
                hitStun = superHitStun,
                impactWeight = HitImpactWeight.Heavy,
                launchVelocity = new Vector2(Mathf.Sign(targetPosition.x - point.x) * 3f, 6f),
                hitFlashColor = Color.white,
                hitFlashDuration = 0.1f,
                reactionTilt = 12f,
                reactionRecovery = 0.25f,
                source = gameObject
            });
        }

        if (processed.Count > 0)
            HitStop.Play(0.08f);
    }

    // --- Смерть -------------------------------------------------------------

    private void OnDied()
    {
        if (State == BossState.Dead)
            return;

        StopAllCoroutines();
        SetState(BossState.Dead);
        Phase = 3;
        busy = false;

        if (hitbox != null)
            hitbox.Deactivate();

        if (health != null)
            health.SetDamageImmune(false);

        if (bodyCollider != null)
            bodyCollider.enabled = false;

        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
        }

        PlayState(DeathStateName, true);

        if (spriteRenderer != null)
            spriteRenderer.color = Color.white;

        if (BossDied != null)
            BossDied();
    }

    // --- Вспомогательное ----------------------------------------------------

    /// <summary>Параметры укуса: ассет, а если его нет — сборка из полей инспектора.</summary>
    private HitData EnsureAttackHit()
    {
        if (attackHit != null)
            return attackHit;

        attackHit = ScriptableObject.CreateInstance<HitData>();
        attackHit.name = "HyenaBossAttack_Runtime";
        attackHit.damage = attackDamage;
        attackHit.knockback = attackKnockback;
        attackHit.hitStop = attackHitStop;
        attackHit.hitStun = attackHitStun;
        attackHit.impactWeight = HitImpactWeight.Heavy;
        attackHit.launchVelocity = Vector2.zero;
        attackHit.hitboxSize = attackHitboxSize;
        attackHit.hitboxOffset = attackHitboxOffset;
        attackHit.cameraShakeStrength = 0.12f;
        attackHit.cameraShakeDuration = 0.1f;
        attackHit.sparkCount = 2;
        attackHit.sparkScale = 1.2f;
        return attackHit;
    }

    private GameObject SpawnVfx(GameObject prefab, Vector2 position, string label)
    {
        if (prefab == null)
        {
            if (!warnedMissingVfx)
            {
                warnedMissingVfx = true;
                Debug.LogWarning($"[boss] префаб VFX '{label}' не назначен — эффект пропущен", this);
            }

            return null;
        }

        return Instantiate(prefab, position, Quaternion.identity);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.9f, 0.2f, 0.2f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, attackRange);

        Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.4f);
        Gizmos.DrawWireSphere(new Vector2(Mathf.Clamp(transform.position.x, fallMinX, fallMaxX), fallY),
            superDamageRadius);

        Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.6f);
        Gizmos.DrawLine(new Vector3(arenaMinX, transform.position.y, 0f),
            new Vector3(arenaMaxX, transform.position.y, 0f));

        Gizmos.color = new Color(0.4f, 1f, 0.4f, 0.7f);
        Gizmos.DrawWireSphere(GroundProbeOrigin(), 0.12f);
    }
}
