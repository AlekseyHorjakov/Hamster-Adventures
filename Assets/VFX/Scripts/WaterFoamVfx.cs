using UnityEngine;

/// <summary>
/// Пена и брызги у свай и у подножия водопада: мягкий квад, который дышит размером и прозрачностью.
/// Цикл бесконечный, запуск автоматический. Слой Ground в префабе — значит, герой всегда сверху.
/// </summary>
[DisallowMultipleComponent]
public sealed class WaterFoamVfx : MonoBehaviour
{
    [SerializeField] private SpriteRenderer foam;
    [Tooltip("Размах пульсации размера")]
    [SerializeField] private float scalePulse = 0.08f;
    [Tooltip("Частота пульсации, Гц")]
    [SerializeField] private float pulseHz = 0.9f;
    [Tooltip("Прозрачность в самой яркой точке")]
    [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.75f;
    [Tooltip("Случайное смещение фазы, чтобы соседние квады не пульсировали синхронно")]
    [SerializeField] private bool randomizePhase = true;

    private Vector3 baseScale;
    private Color baseColor;
    private float phase;

    private void Awake()
    {
        if (foam == null)
            foam = GetComponentInChildren<SpriteRenderer>();

        if (foam != null)
        {
            baseScale = foam.transform.localScale;
            baseColor = foam.color;
        }

        phase = randomizePhase ? Random.Range(0f, Mathf.PI * 2f) : 0f;
    }

    private void Update()
    {
        if (foam == null)
            return;

        float wave = Mathf.Sin(Time.time * pulseHz * Mathf.PI * 2f + phase);

        foam.transform.localScale = baseScale * (1f + wave * scalePulse);

        Color color = baseColor;
        color.a = baseColor.a * maxAlpha * Mathf.Lerp(0.55f, 1f, 0.5f + 0.5f * wave);
        foam.color = color;
    }
}
