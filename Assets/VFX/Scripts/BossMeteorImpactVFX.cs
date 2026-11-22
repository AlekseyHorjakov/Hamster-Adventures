using UnityEngine;

/// <summary>
/// Удар метеоритом в точке падения босса: столб пыли, ударная волна по земле, обломки и вспышка.
/// Полная длительность 0.8 с, после проигрывания объект удаляется сам.
/// Не наносит урон: точку и радиус задаёт геймплей, эффект только показывает событие.
/// </summary>
[DisallowMultipleComponent]
public sealed class BossMeteorImpactVFX : MonoBehaviour
{
    [Header("Слои эффекта")]
    [Tooltip("Столб пыли в точке удара")]
    [SerializeField] private SpriteRenderer dust;
    [Tooltip("Ударная волна, расходящаяся по земле")]
    [SerializeField] private SpriteRenderer shockwave;
    [Tooltip("Короткая белая вспышка в момент контакта")]
    [SerializeField] private SpriteRenderer flash;
    [Tooltip("Разлетающиеся обломки")]
    [SerializeField] private SpriteRenderer[] debris;

    [Header("Тайминги")]
    [SerializeField] private float duration = 0.8f;
    [Tooltip("За сколько секунд расходится ударная волна")]
    [SerializeField] private float shockwaveTime = 0.45f;
    [Tooltip("За сколько гаснет вспышка")]
    [SerializeField] private float flashTime = 0.12f;

    [Header("Размеры")]
    [Tooltip("Радиус поражения в юнитах (по контракту 4.0)")]
    [SerializeField] private float radius = 4f;
    [Tooltip("Насколько высоко поднимается столб пыли")]
    [SerializeField] private float dustHeight = 3.4f;
    [Tooltip("Разлёт обломков от точки удара")]
    [SerializeField] private float debrisSpread = 3.2f;

    private float elapsed;
    private bool playing;

    private Vector3 dustUnitScale = Vector3.one;
    private Vector3 shockwaveUnitScale = Vector3.one;
    private Vector3 flashUnitScale = Vector3.one;
    private Vector3[] debrisUnitScale;
    private Vector2[] debrisDirections;
    private Color dustColor = Color.white;
    private Color shockwaveColor = Color.white;
    private Color flashColor = Color.white;
    private Color[] debrisColors;
    private Vector3 dustBasePosition;

    private void Awake()
    {
        dustUnitScale = MeasureUnitScale(dust);
        shockwaveUnitScale = MeasureUnitScale(shockwave);
        flashUnitScale = MeasureUnitScale(flash);

        if (dust != null)
        {
            dustColor = dust.color;
            dustBasePosition = dust.transform.localPosition;
        }

        if (shockwave != null)
            shockwaveColor = shockwave.color;
        if (flash != null)
            flashColor = flash.color;

        CacheDebris();
        SetHidden();
    }

    private void OnEnable()
    {
        Play();
    }

    /// <summary>Перезапускает эффект. Радиус можно переопределить на месте падения.</summary>
    public void Play(float radiusOverride = -1f)
    {
        if (radiusOverride > 0f)
            radius = radiusOverride;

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
        // Столб пыли: быстро вырастает вверх и медленно оседает, гаснет к концу.
        if (dust != null)
        {
            float rise = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration * 0.45f));
            float height = dustHeight * Mathf.Lerp(0.15f, 1f, 1f - (1f - rise) * (1f - rise));
            dust.transform.localScale = new Vector3(
                dustUnitScale.x * Mathf.Lerp(radius * 1.1f, radius * 1.6f, rise),
                dustUnitScale.y * height,
                1f);
            dust.transform.localPosition = dustBasePosition + Vector3.up * (height * 0.5f);

            Color color = dustColor;
            color.a = dustColor.a * Mathf.Clamp01(1f - Mathf.Max(0f, t - 0.35f) / 0.65f);
            dust.color = color;
        }

        // Ударная волна: расходится по земле до радиуса поражения и гаснет.
        if (shockwave != null)
        {
            float wave = Mathf.Clamp01(t / Mathf.Max(0.01f, shockwaveTime / Mathf.Max(0.01f, duration)));
            float waveRadius = Mathf.Lerp(radius * 0.2f, radius * 1.5f, 1f - (1f - wave) * (1f - wave));
            shockwave.transform.localScale = shockwaveUnitScale * (waveRadius * 2f);

            Color color = shockwaveColor;
            color.a = shockwaveColor.a * Mathf.Clamp01(1f - wave);
            shockwave.color = color;
        }

        // Вспышка: короткий яркий кадр в момент контакта.
        if (flash != null)
        {
            float flashT = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, flashTime));
            flash.transform.localScale = flashUnitScale * Mathf.LerpUnclamped(radius * 0.9f, radius * 1.4f, flashT);

            Color color = flashColor;
            color.a = flashColor.a * (1f - flashT);
            flash.color = color;
        }

        // Обломки: летят по дуге и падают к концу эффекта.
        if (debris != null)
        {
            for (int i = 0; i < debris.Length; i++)
            {
                SpriteRenderer chunk = debris[i];
                if (chunk == null)
                    continue;

                Vector2 direction = debrisDirections[i];
                float horizontal = debrisSpread * Mathf.Lerp(0f, 1f, Mathf.Clamp01(t / 0.75f));
                float vertical = dustHeight * 0.9f * Mathf.Sin(Mathf.Clamp01(t / 0.7f) * Mathf.PI);

                chunk.transform.localPosition = new Vector3(
                    direction.x * horizontal,
                    direction.y * horizontal * 0.35f + vertical,
                    0f);

                chunk.transform.localRotation = Quaternion.Euler(0f, 0f, direction.x * 420f * t);

                Color color = debrisColors[i];
                color.a = debrisColors[i].a * Mathf.Clamp01(1f - Mathf.Max(0f, t - 0.55f) / 0.45f);
                chunk.color = color;
            }
        }
    }

    private void CacheDebris()
    {
        if (debris == null || debris.Length == 0)
        {
            debrisUnitScale = new Vector3[0];
            debrisDirections = new Vector2[0];
            debrisColors = new Color[0];
            return;
        }

        debrisUnitScale = new Vector3[debris.Length];
        debrisDirections = new Vector2[debris.Length];
        debrisColors = new Color[debris.Length];

        for (int i = 0; i < debris.Length; i++)
        {
            SpriteRenderer chunk = debris[i];
            if (chunk == null)
            {
                debrisDirections[i] = Vector2.up;
                debrisUnitScale[i] = Vector3.one;
                continue;
            }

            debrisUnitScale[i] = chunk.transform.localScale;
            debrisColors[i] = chunk.color;

            // Направление разлёта — из расстановки в префабе, иначе по кругу.
            Vector3 local = chunk.transform.localPosition;
            Vector2 direction = new Vector2(local.x, local.y);
            debrisDirections[i] = direction.sqrMagnitude > 0.0001f
                ? direction.normalized
                : (Vector2)(Quaternion.Euler(0f, 0f, i * (360f / debris.Length)) * Vector3.up);
        }
    }

    private void SetHidden()
    {
        if (dust != null)
        {
            Color color = dustColor;
            color.a = 0f;
            dust.color = color;
        }

        if (shockwave != null)
        {
            Color color = shockwaveColor;
            color.a = 0f;
            shockwave.color = color;
        }

        if (flash != null)
        {
            Color color = flashColor;
            color.a = 0f;
            flash.color = color;
        }

        if (debris == null)
            return;

        for (int i = 0; i < debris.Length; i++)
        {
            if (debris[i] == null)
                continue;

            Color color = debrisColors[i];
            color.a = 0f;
            debris[i].color = color;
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

        // Масштаб, при котором спрайт занимает ровно 1 юнит по большей стороне.
        return Vector3.one * (1f / largest);
    }
}
