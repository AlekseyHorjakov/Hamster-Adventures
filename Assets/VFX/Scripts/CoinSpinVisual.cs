using UnityEngine;

/// <summary>
/// Вращение монеты без кадров: спрайт сжимается по X и снова разжимается, читаясь как оборот,
/// плюс лёгкое покачивание по вертикали. Нужен потому, что отдельного листа кадров монеты в проекте нет
/// (есть один спрайт `Reward_Coin`). Когда 2D Artist нарежет `Reward_Coin_01..08`,
/// этот скрипт можно отключить и перейти на AnimationClip.
/// </summary>
[DisallowMultipleComponent]
public sealed class CoinSpinVisual : MonoBehaviour
{
    [SerializeField] private Transform visual;
    [Tooltip("Оборотов в секунду")]
    [SerializeField] private float spinsPerSecond = 0.8f;
    [Tooltip("Насколько сильно спрайт сжимается по X в «ребре»")]
    [SerializeField, Range(0.02f, 0.6f)] private float edgeScaleX = 0.14f;
    [Tooltip("Амплитуда покачивания, юниты")]
    [SerializeField] private float bobAmplitude = 0.06f;
    [Tooltip("Частота покачивания, Гц")]
    [SerializeField] private float bobHz = 0.7f;

    private Vector3 baseScale;
    private Vector3 basePosition;
    private float phase;

    private void Awake()
    {
        if (visual == null)
        {
            SpriteRenderer renderer = GetComponentInChildren<SpriteRenderer>();
            visual = renderer != null ? renderer.transform : transform;
        }

        baseScale = visual.localScale;
        basePosition = visual.localPosition;
        phase = Random.Range(0f, Mathf.PI * 2f);
    }

    private void Update()
    {
        if (visual == null)
            return;

        float t = Time.time * spinsPerSecond * Mathf.PI * 2f + phase;

        // |cos| даёт сжатие к «ребру» и обратно — без артефактов отрицательного масштаба.
        float squeeze = Mathf.Lerp(edgeScaleX, 1f, Mathf.Abs(Mathf.Cos(t)));

        visual.localScale = new Vector3(baseScale.x * squeeze, baseScale.y, baseScale.z);
        visual.localPosition = basePosition + Vector3.up * (Mathf.Sin(t * bobHz / Mathf.Max(0.01f, spinsPerSecond) ) * bobAmplitude);
    }
}
