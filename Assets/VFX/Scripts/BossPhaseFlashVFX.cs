using UnityEngine;

/// <summary>
/// Вспышка смены фазы босса: расходящееся кольцо, белая заливка силуэта и радиальные искры.
/// Живёт 0.4 с и уничтожает себя сама. Не управляет геймплеем: только читаемость события.
/// </summary>
[DisallowMultipleComponent]
public sealed class BossPhaseFlashVFX : MonoBehaviour
{
    [Header("Слои эффекта")]
    [SerializeField] private SpriteRenderer ring;
    [SerializeField] private SpriteRenderer flash;
    [SerializeField] private SpriteRenderer[] sparks;

    [Header("Тайминги")]
    [Tooltip("Полная длительность эффекта, после неё объект удаляется")]
    [SerializeField] private float duration = 0.4f;
    [Tooltip("Заполнение белой заливки — доля от duration")]
    [SerializeField] private float flashShare = 0.45f;

    [Header("Масштабы")]
    [SerializeField] private float ringStartScale = 0.4f;
    [SerializeField] private float ringEndScale = 3.5f;
    [SerializeField] private float flashEndScale = 1.7f;
    [SerializeField] private float sparkTravel = 1.9f;

    private float elapsed;
    private bool playing;
    private Color ringColor;
    private Color flashColor;
    private Color[] sparkColors;
    private Vector2[] sparkDirections;
    private Vector3 ringBaseScale;
    private Vector3 flashBaseScale;

    private void Awake()
    {
        if (ring != null)
        {
            ringColor = ring.color;
            ringBaseScale = ring.transform.localScale;
        }

        if (flash != null)
        {
            flashColor = flash.color;
            flashBaseScale = flash.transform.localScale;
        }

        CacheSparks();
        SetHidden();
    }

    private void OnEnable()
    {
        Play();
    }

    /// <summary>Перезапускает эффект с начала. Вызывать после Instantiate при пуле объектов.</summary>
    public void Play()
    {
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
        // Кольцо: быстро разлетается и гаснет.
        if (ring != null)
        {
            float ease = 1f - (1f - t) * (1f - t);
            float scale = Mathf.LerpUnclamped(ringStartScale, ringEndScale, ease);
            ring.transform.localScale = ringBaseScale * scale;

            Color color = ringColor;
            color.a = ringColor.a * Mathf.Clamp01(1f - t * 1.05f);
            ring.color = color;
        }

        // Заливка силуэта: короткая яркая вспышка в начале.
        if (flash != null)
        {
            float flashT = Mathf.Clamp01(t / Mathf.Max(0.01f, flashShare));
            flash.transform.localScale = flashBaseScale * Mathf.LerpUnclamped(1f, flashEndScale, flashT);

            Color color = flashColor;
            color.a = flashColor.a * (1f - flashT);
            flash.color = color;
        }

        // Искры: летят от центра равномерно по кругу и гаснут.
        if (sparks != null)
        {
            for (int i = 0; i < sparks.Length; i++)
            {
                SpriteRenderer spark = sparks[i];
                if (spark == null)
                    continue;

                Vector2 direction = sparkDirections[i];
                spark.transform.localPosition = direction * (sparkTravel * t);

                Color color = sparkColors[i];
                color.a = sparkColors[i].a * Mathf.Clamp01(1f - t * 1.15f);
                spark.color = color;
            }
        }
    }

    private void CacheSparks()
    {
        if (sparks == null || sparks.Length == 0)
        {
            sparkColors = new Color[0];
            sparkDirections = new Vector2[0];
            return;
        }

        sparkColors = new Color[sparks.Length];
        sparkDirections = new Vector2[sparks.Length];

        for (int i = 0; i < sparks.Length; i++)
        {
            SpriteRenderer spark = sparks[i];
            if (spark == null)
            {
                sparkDirections[i] = Vector2.up;
                continue;
            }

            sparkColors[i] = spark.color;

            Vector3 local = spark.transform.localPosition;
            Vector2 direction = new Vector2(local.x, local.y);

            // Направление берём из расстановки в префабе; если искра стоит в центре — по индексу.
            sparkDirections[i] = direction.sqrMagnitude > 0.0001f
                ? direction.normalized
                : (Vector2)(Quaternion.Euler(0f, 0f, i * (360f / sparks.Length)) * Vector3.up);
        }
    }

    private void SetHidden()
    {
        if (ring != null)
        {
            Color color = ringColor;
            color.a = 0f;
            ring.color = color;
        }

        if (flash != null)
        {
            Color color = flashColor;
            color.a = 0f;
            flash.color = color;
        }

        if (sparks == null)
            return;

        for (int i = 0; i < sparks.Length; i++)
        {
            if (sparks[i] == null)
                continue;

            Color color = sparkColors[i];
            color.a = 0f;
            sparks[i].color = color;
        }
    }
}
