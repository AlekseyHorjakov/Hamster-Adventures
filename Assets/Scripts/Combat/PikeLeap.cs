using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Щука-ловушка у переправы. Сидит под водой, выпрыгивает дугой и перелетает
/// через одну платформу (или промежуток), при контакте в полёте снимает часть
/// здоровья героя и отбрасывает, затем падает в воду с другой стороны.
///
/// Убить нельзя: <see cref="Health"/> на объекте нет, хитбоксы игроков её не берут.
/// Маршрут не блокирует: все коллайдеры объекта принудительно выключаются в Awake,
/// а спрайт виден только во время прыжка.
///
/// Все числа поведения — в инспекторе (<see cref="jumpDistance"/>, <see cref="jumpHeight"/>,
/// <see cref="jumpInterval"/>, <see cref="damage"/>), координаты не захардкожены:
/// точка выхода из воды — позиция объекта, точка падения — позиция ± jumpDistance.
/// </summary>
[DisallowMultipleComponent]
public sealed class PikeLeap : MonoBehaviour
{
    [Header("Анимация")]
    [SerializeField] private SpriteRenderer visual;
    [SerializeField] private Sprite[] frames;

    [Tooltip("Animator щуки (контроллер Pike.controller, состояние Pike_Jump). " +
             "Если не назначен — работает ручная смена кадров из массива frames")]
    [SerializeField] private Animator animator;

    [SerializeField] private string jumpStateName = "Pike_Jump";

    [Tooltip("Отразить спрайт по X (направление взгляда щуки)")]
    [SerializeField] private bool flipX;

    [Header("Ритм и траектория")]
    [Tooltip("Пауза под водой между прыжками, сек.")]
    [FormerlySerializedAs("restTime")]
    [SerializeField] private float jumpInterval = 2.2f;

    [Tooltip("Длительность всего прыжка (полёт по дуге), сек.")]
    [SerializeField] private float leapTime = 1.2f;

    [SerializeField] private float startDelay = 0.5f;

    [Tooltip("Дальность полёта по X в юнитах мира: щука перелетает платформу/промежуток")]
    [SerializeField] private float jumpDistance = 5f;

    [Tooltip("Высота дуги над водой в юнитах мира (может быть увеличена автоматически, " +
             "если платформа выше — см. плато clearance)")]
    [SerializeField] private float jumpHeight = 2.2f;

    [Tooltip("Гарантированный зазор над верхом платформы, юниты")]
    [SerializeField] private float leapClearance = 0.4f;

    [Tooltip("Прыгать попеременно вправо/влево (иначе всегда в одну сторону)")]
    [SerializeField] private bool alternateDirection = true;

    [Tooltip("Стартовое направление: 1 = вправо, -1 = влево")]
    [SerializeField] private int startDirection = 1;

    [Header("Движение объекта")]
    [Tooltip("Двигаем сам объект по дуге. Выключите, если кадры листа нарисованы " +
             "со смещением (тогда движение уже в спрайте)")]
    [SerializeField] private bool moveTransform = true;

    [Tooltip("Какая доля дуги уже нарисована в кадрах: 0 = не нарисована, 1 = вся")]
    [SerializeField, Range(0f, 1f)] private float frameMotionFactor;

    [Header("Урон")]
    [Tooltip("Фиксированный урон. 0 = брать долю от максимума здоровья героя")]
    [SerializeField] private float damage;

    [Tooltip("Доля максимального здоровья героя (если damage = 0)")]
    [SerializeField, Range(0.05f, 1f)] private float damageShare = 0.5f;

    [Tooltip("Смещение центра хитбокса от объекта (в локальных юнитах, масштабируется)")]
    [SerializeField] private Vector2 hitCenterOffset = new Vector2(0f, 1.7f);

    [Tooltip("Радиус хитбокса (в локальных юнитах, масштабируется вместе с объектом)")]
    [SerializeField] private float hitRadius = 1.4f;

    [Tooltip("Доля длительности полёта, когда щука опасна (начало/конец)")]
    [SerializeField, Range(0f, 0.5f)] private float hitWindowInset = 0.12f;

    [Tooltip("Щука бьёт только цели, чьи ступни не выше этого уровня над водой: " +
             "стоящий на платформе над щукой игрок в безопасности")]
    [SerializeField] private float damageHeightAboveWater = 2.5f;

    [SerializeField] private float knockbackSpeed = 10f;
    [SerializeField] private float knockbackLift = 6f;
    [SerializeField] private float hitStop = 0.06f;
    [SerializeField] private HitImpactWeight impactWeight = HitImpactWeight.Heavy;

    [Header("Проверка препятствий")]
    [Tooltip("Слои, которые считаются укрытием: щука не бьёт сквозь них")]
    [SerializeField] private LayerMask obstacleMask = ~0;

    [Tooltip("Считать препятствием триггеры (обычно нет: вода/зоны — триггеры)")]
    [SerializeField] private bool obstaclesIncludeTriggers;

    [Tooltip("Не прыгать, если сверху вплотную платформа (щука под мостом)")]
    [SerializeField] private bool skipLeapWhenUnderCover = true;

    [Header("VFX (необязательно)")]
    [Tooltip("Всплеск при выходе из воды и при падении обратно")]
    [SerializeField] private GameObject splashPrefab;

    [Header("Отладка")]
    [SerializeField] private bool logLeaps;

    /// <summary>Щука вышла из воды или ушла под воду — точка всплеска.</summary>
    public event Action<Vector2> Splashed;

    /// <summary>Щука попала по герою.</summary>
    public event Action<Health> HitHero;

    private readonly HashSet<Health> hitThisLeap = new HashSet<Health>();

    private Vector2 homePosition;
    private float timer;
    private bool leaping;
    private float elapsed;
    private int lastFrame = -1;
    private int direction = 1;
    private float leapApex;
    private Vector2 leapStart;
    private Vector2 leapEnd;
    private bool warnedNoFrames;
    private bool warnedBlockingCollider;

    /// <summary>Идёт ли сейчас прыжок.</summary>
    public bool IsLeaping => leaping;

    private void Awake()
    {
        if (visual == null)
            visual = GetComponentInChildren<SpriteRenderer>(true);

        if (animator == null)
            animator = GetComponentInChildren<Animator>(true);

        if (animator != null)
            ValidateAnimator();

        if (visual != null)
            visual.flipX = flipX;

        homePosition = transform.position;
        direction = startDirection >= 0 ? 1 : -1;

        // Ловушка не должна быть физической опорой и не должна перекрывать проход:
        // хитбоксы игроков работают через OverlapBox, коллайдер щуке не нужен.
        Collider2D[] colliders = GetComponentsInChildren<Collider2D>(true);

        foreach (Collider2D collider in colliders)
        {
            if (collider == null || !collider.enabled)
                continue;

            collider.enabled = false;

            if (!warnedBlockingCollider)
            {
                warnedBlockingCollider = true;
                Debug.LogWarning("[PikeLeap] коллайдер щуки отключён, чтобы не блокировать маршрут: " +
                                 collider.name, this);
            }
        }

        SetVisible(false);
    }

    private void OnEnable()
    {
        transform.position = homePosition;
        timer = -Mathf.Max(0f, startDelay);
        leaping = false;
        elapsed = 0f;
        lastFrame = -1;
        SetVisible(false);
    }

    private void Update()
    {
        if (!leaping)
        {
            timer += Time.deltaTime;

            if (timer >= Mathf.Max(0.05f, jumpInterval))
                TryStartLeap();

            return;
        }

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, leapTime));

        ApplyArc(t);
        ShowFrame(t);

        if (t >= hitWindowInset && t <= 1f - hitWindowInset)
            TryHit(t);

        if (t >= 1f)
            EndLeap();
    }

    // --- Прыжок -------------------------------------------------------------

    private void TryStartLeap()
    {
        if (skipLeapWhenUnderCover && IsUnderCover())
        {
            // Под мостом/платформой не выпрыгиваем: иначе щука «пройдёт» сквозь бетон.
            timer = 0f;
            return;
        }

        StartLeap();
    }

    private void StartLeap()
    {
        leaping = true;
        elapsed = 0f;
        hitThisLeap.Clear();
        lastFrame = -1;

        leapStart = homePosition;
        leapEnd = homePosition + new Vector2(direction * jumpDistance, 0f);
        leapApex = Mathf.Max(jumpHeight, RequiredApex());

        if (!warnedNoFrames && (frames == null || frames.Length == 0))
        {
            warnedNoFrames = true;
            Debug.LogWarning("[PikeLeap] кадры не назначены — прыжок идёт без спрайта, " +
                             "работают только хитбокс и всплеск", this);
        }

        SetVisible(true);
        PlayJumpState();
        SpawnSplash(leapStart);

        if (logLeaps)
            Debug.Log($"[PikeLeap] прыжок {leapStart.x:0.0} -> {leapEnd.x:0.0}, apex {leapApex:0.00}", this);
    }

    private void EndLeap()
    {
        leaping = false;
        timer = 0f;

        SpawnSplash(leapEnd);
        SetVisible(false);
        transform.position = homePosition;

        if (alternateDirection)
            direction = -direction;
    }

    /// <summary>Точка на дуге в момент t (0..1). Используется и для визуала, и для хитбокса.</summary>
    private Vector2 ArcPoint(float t)
    {
        float x = Mathf.Lerp(leapStart.x, leapEnd.x, t);
        float y = leapStart.y + 4f * leapApex * t * (1f - t);
        return new Vector2(x, y);
    }

    private void ApplyArc(float t)
    {
        if (!moveTransform)
            return;

        // Если часть дуги нарисована в кадрах — двигаем объект только на остаток.
        float remaining = 1f - Mathf.Clamp01(frameMotionFactor);
        Vector2 point = Vector2.Lerp(homePosition, ArcPoint(t), remaining);
        transform.position = point;
    }

    /// <summary>
    /// Высота дуги, при которой щука гарантированно проходит над платформой
    /// между водой и точкой падения (координаты не хардкодятся — берутся из сцены).
    /// </summary>
    private float RequiredApex()
    {
        float waterY = homePosition.y;
        float required = jumpHeight;
        const int samples = 7;

        for (int i = 1; i <= samples; i++)
        {
            float t = i / (float)(samples + 1);
            float sampleX = Mathf.Lerp(leapStart.x, leapEnd.x, t);

            // Ищем верх первого твёрдого коллайдера над водой в этой точке.
            RaycastHit2D[] hits = Physics2D.RaycastAll(
                new Vector2(sampleX, waterY), Vector2.up, 40f, obstacleMask);

            float top = waterY;

            foreach (RaycastHit2D hit in hits)
            {
                if (!IsSolidObstacle(hit.collider, out float hitTop))
                    continue;

                if (hitTop > top)
                    top = hitTop;
            }

            float needed = top - waterY + leapClearance;

            if (needed > required)
                required = needed;
        }

        return Mathf.Max(jumpHeight, required);
    }

    private bool IsUnderCover()
    {
        RaycastHit2D[] hits = Physics2D.RaycastAll(homePosition, Vector2.up, 2.5f, obstacleMask);

        foreach (RaycastHit2D hit in hits)
        {
            if (IsSolidObstacle(hit.collider, out _))
                return true;
        }

        return false;
    }

    // --- Урон ---------------------------------------------------------------

    private void TryHit(float t)
    {
        Vector2 center = ArcPoint(t) + ScaledHitOffset();

        Collider2D[] hits = Physics2D.OverlapCircleAll(center, ScaledHitRadius());
        float amount = 0f;

        foreach (Collider2D hit in hits)
        {
            Health health = hit.GetComponentInParent<Health>();

            if (health == null || !health.IsAlive)
                continue;

            if (health.GetComponentInParent<HamsterMovement>() == null)
                continue;

            if (!hitThisLeap.Add(health))
                continue;

            // Платформа над щукой защищает: бьём только тех, кто на уровне воды или ниже.
            // Иначе дуга, поднятая RequiredApex над платформой, задевала бы стоящего на ней игрока.
            if (FeetHeight(health) > homePosition.y + damageHeightAboveWater)
                continue;

            // Не бьём сквозь платформу, на которой стоит герой.
            if (!HasClearPath(center, health))
                continue;

            Vector2 heroPoint = health.transform.position;
            Vector2 dir = heroPoint - center;

            if (dir.sqrMagnitude < 0.01f)
                dir = new Vector2(direction, 0f);

            if (amount <= 0f)
                amount = damage > 0f ? damage : Mathf.Max(1f, health.Max * damageShare);

            health.TakeDamage(new DamageInfo
            {
                amount = amount,
                hitPoint = center,
                knockback = new Vector2(Mathf.Sign(dir.x) * knockbackSpeed, knockbackLift),
                hitStop = hitStop,
                hitStun = 0.35f,
                impactWeight = impactWeight,
                hitFlashColor = Color.white,
                hitFlashDuration = 0.08f,
                reactionTilt = 12f,
                reactionRecovery = 0.35f,
                source = gameObject
            });

            if (HitHero != null)
                HitHero(health);
        }
    }

    /// <summary>Нижняя точка цели: по коллайдеру, иначе по трансформу.</summary>
    private static float FeetHeight(Health target)
    {
        Collider2D collider = target.GetComponentInParent<Collider2D>();
        return collider != null ? collider.bounds.min.y : target.transform.position.y;
    }

    /// <summary>Линия от щуки до героя не должна пересекать твёрдую геометрию.</summary>
    private bool HasClearPath(Vector2 from, Health target)
    {
        Vector2 to = target.transform.position;

        if (target.TryGetComponent<Collider2D>(out Collider2D targetCollider))
            to = targetCollider.bounds.center;

        RaycastHit2D[] hits = Physics2D.LinecastAll(from, to);

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null)
                continue;

            // Героя и самого себя пропускаем.
            Health hitHealth = hit.collider.GetComponentInParent<Health>();

            if (hitHealth != null)
                continue;

            if (!IsSolidObstacle(hit.collider, out _))
                continue;

            return false;
        }

        return true;
    }

    private bool IsSolidObstacle(Collider2D collider, out float topY)
    {
        topY = 0f;

        if (collider == null)
            return false;

        if (collider.transform.IsChildOf(transform))
            return false;

        if (collider.isTrigger && !obstaclesIncludeTriggers)
            return false;

        if (!collider.enabled || !collider.gameObject.activeInHierarchy)
            return false;

        // Игроки и враги — не укрытие.
        if (collider.GetComponentInParent<Health>() != null)
            return false;

        topY = collider.bounds.max.y;
        return true;
    }

    // --- Масштаб и визуал ---------------------------------------------------

    /// <summary>
    /// Средний масштаб объекта: хитбокс и смещение растут вместе со спрайтом,
    /// поэтому после увеличения щуки (2D Artist) точки остаются корректными.
    /// </summary>
    private float VisualScale
    {
        get
        {
            Vector3 scale = transform.lossyScale;
            float average = (Mathf.Abs(scale.x) + Mathf.Abs(scale.y)) * 0.5f;
            return Mathf.Max(0.01f, average);
        }
    }

    private Vector2 ScaledHitOffset()
    {
        return hitCenterOffset * VisualScale;
    }

    private float ScaledHitRadius()
    {
        return Mathf.Max(0.05f, hitRadius * VisualScale);
    }

    private void ShowFrame(float t)
    {
        // Если Animator с контроллером назначен — кадры крутит он,
        // массив frames остаётся фолбэком для префаба без аниматора.
        if (HasAnimator)
            return;

        if (frames == null || frames.Length == 0 || visual == null)
            return;

        int index = Mathf.Clamp(Mathf.FloorToInt(t * frames.Length), 0, frames.Length - 1);

        if (index == lastFrame)
            return;

        lastFrame = index;
        visual.sprite = frames[index];
    }

    private void SpawnSplash(Vector2 position)
    {
        if (splashPrefab != null)
            Instantiate(splashPrefab, position, Quaternion.identity);

        if (Splashed != null)
            Splashed(position);
    }

    private void SetVisible(bool visible)
    {
        if (visual != null)
            visual.enabled = visible;
    }

    // --- Аниматор -----------------------------------------------------------

    /// <summary>Есть ли Animator с назначенным контроллером (иначе кадры из frames).</summary>
    private bool HasAnimator => animator != null && animator.runtimeAnimatorController != null;

    private void PlayJumpState()
    {
        if (!HasAnimator)
            return;

        // Проверяем имя состояния: Play с несуществующим именем молча ничего не делает.
        if (!animator.HasState(0, Animator.StringToHash(jumpStateName)))
            return;

        animator.Play(jumpStateName, 0, 0f);
    }

    private void ValidateAnimator()
    {
        if (!HasAnimator)
        {
            Debug.LogWarning("[PikeLeap] Animator назначен, но контроллер пуст — " +
                             "работаю по массиву кадров frames", this);
            return;
        }

        if (!animator.HasState(0, Animator.StringToHash(jumpStateName)))
        {
            Debug.LogError($"[PikeLeap] состояния '{jumpStateName}' нет в контроллере " +
                           $"'{animator.runtimeAnimatorController.name}' у {name} — прыжок будет без анимации", this);
        }

        // Клип Pike_Jump анимирует путь "Visual". Если такого дочернего объекта нет,
        // кадры не проиграются, и щука останется неподвижным спрайтом.
        if (transform.Find("Visual") == null && animator.transform == transform)
        {
            Debug.LogWarning($"[PikeLeap] у {name} нет дочернего 'Visual', а Clip анимирует путь " +
                             "'Visual' — спрайт не будет меняться. Переименуйте дочерний объект со " +
                             "SpriteRenderer в 'Visual' или положите Animator на него", this);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector2 anchor = Application.isPlaying ? homePosition : (Vector2)transform.position;
        Vector2 end = anchor + new Vector2(direction * jumpDistance, 0f);
        float apex = Mathf.Max(jumpHeight, 0f);

        Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.8f);
        Gizmos.DrawLine(anchor, end);

        const int steps = 12;
        Vector2 previous = anchor;

        for (int i = 1; i <= steps; i++)
        {
            float t = i / (float)steps;
            Vector2 point = new Vector2(
                Mathf.Lerp(anchor.x, end.x, t),
                anchor.y + 4f * apex * t * (1f - t));

            Gizmos.DrawLine(previous, point);
            previous = point;
        }

        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.6f);
        Gizmos.DrawWireSphere(anchor + (Vector2)(Vector3.Scale(hitCenterOffset, transform.lossyScale)),
            Mathf.Max(0.05f, hitRadius * ((Mathf.Abs(transform.lossyScale.x) + Mathf.Abs(transform.lossyScale.y)) * 0.5f)));
    }
}
