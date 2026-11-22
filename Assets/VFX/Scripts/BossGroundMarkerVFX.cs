using UnityEngine;

/// <summary>
/// Телеграф удара босса по земле: кольцо радиуса поражения, которое пульсирует и сжимается,
/// показывая игроку момент падения. Рисуется под персонажами (слой Ground), сам себя удаляет.
/// Геймплей не трогает: радиус и длительность получает извне.
/// </summary>
[DisallowMultipleComponent]
public sealed class BossGroundMarkerVFX : MonoBehaviour
{
    [Header("Слои эффекта")]
    [Tooltip("Внешнее кольцо — граница радиуса поражения")]
    [SerializeField] private SpriteRenderer ring;
    [Tooltip("Внутренняя заливка — пульсирует, показывает, что удар ещё готовится")]
    [SerializeField] private SpriteRenderer core;

    [Header("Радиус и время")]
    [Tooltip("Радиус поражения в юнитах (по контракту 4.0)")]
    [SerializeField] private float radius = 4f;
    [Tooltip("Длительность телеграфа: за это время кольцо сжимается до финального размера")]
    [SerializeField] private float duration = 1.6f;
    [Tooltip("Доля радиуса, до которой сжимается кольцо к моменту удара")]
    [SerializeField] private float endRadiusFactor = 0.28f;
    [Tooltip("Частота пульсации в герцах")]
    [SerializeField] private float pulseHz = 3.2f;

    [Header("Прозрачность")]
    [SerializeField] private float ringAlpha = 0.85f;
    [SerializeField] private float coreAlpha = 0.3f;

    private float elapsed;
    private bool playing;
    private Vector3 ringUnitScale = Vector3.one;
    private Vector3 coreUnitScale = Vector3.one;
    private Color ringColor = Color.white;
    private Color coreColor = Color.white;

    private void Awake()
    {
        ringUnitScale = MeasureUnitScale(ring);
        coreUnitScale = MeasureUnitScale(core);

        if (ring != null)
            ringColor = ring.color;
        if (core != null)
            coreColor = core.color;
    }

    private void OnEnable()
    {
        Play();
    }

    /// <summary>Запускает телеграф. Радиус и длительность можно переопределить на месте.</summary>
    public void Play(float radiusOverride = -1f, float durationOverride = -1f)
    {
        if (radiusOverride > 0f)
            radius = radiusOverride;
        if (durationOverride > 0f)
            duration = durationOverride;

        elapsed = 0f;
        playing = true;
        Apply(0f);
    }

    private void Update()
    {
        if (!playing)
            return;

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
        Apply(t);

        if (t >= 1f)
        {
            playing = false;
            Destroy(gameObject);
        }
    }

    private void Apply(float t)
    {
        // Внешнее кольцо сжимается к центру: чем ближе удар, тем меньше окно реакции визуально.
        if (ring != null)
        {
            float currentRadius = Mathf.Lerp(radius, radius * endRadiusFactor, t);
            ring.transform.localScale = ringUnitScale * (currentRadius * 2f);

            Color color = ringColor;
            color.a = ringAlpha * Mathf.Lerp(0.55f, 1f, t);
            ring.color = color;
        }

        // Заливка пульсирует и к концу становится плотнее — «сейчас рванёт».
        if (core != null)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(elapsed * pulseHz * Mathf.PI * 2f);
            float coreRadius = Mathf.Lerp(radius, radius * endRadiusFactor, t) * Mathf.Lerp(0.75f, 1.05f, pulse);
            core.transform.localScale = coreUnitScale * (coreRadius * 2f);

            Color color = coreColor;
            color.a = coreAlpha * Mathf.Lerp(0.45f, 1f, t) * Mathf.Lerp(0.8f, 1.15f, pulse);
            core.color = color;
        }
    }

    private static Vector3 MeasureUnitScale(SpriteRenderer renderer)
    {
        if (renderer == null || renderer.sprite == null)
            return Vector3.one;

        Vector2 size = renderer.sprite.bounds.size;
        float largest = Mathf.Max(size.x, size.y);
        if (largest <= 0.0001f)
            return Vector3.one;

        // Возвращаем масштаб, при котором спрайт занимает ровно 1 юнит по большей стороне.
        return Vector3.one * (1f / largest);
    }
}
