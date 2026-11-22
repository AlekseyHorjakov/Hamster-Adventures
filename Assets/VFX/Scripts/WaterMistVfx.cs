using UnityEngine;

/// <summary>
/// Дымка у водопада: несколько мягких квадов медленно всплывают, дышат размером и мерцают.
/// Цикл бесконечный, запуск автоматический. Ставится на слой Ground — значит, всегда под персонажем.
/// </summary>
[DisallowMultipleComponent]
public sealed class WaterMistVfx : MonoBehaviour
{
    [SerializeField] private SpriteRenderer[] puffs;
    [Tooltip("Скорость всплытия в юнитах в секунду")]
    [SerializeField] private float riseSpeed = 0.45f;
    [Tooltip("Высота подъёма до сброса, юниты")]
    [SerializeField] private float riseHeight = 2.2f;
    [Tooltip("Прозрачность в самой плотной точке")]
    [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.32f;
    [Tooltip("Размах «дыхания» размера")]
    [SerializeField] private float scaleBreath = 0.18f;
    [Tooltip("Скорость дыхания, Гц")]
    [SerializeField] private float breathHz = 0.22f;

    private float[] offsets;
    private float[] phases;
    private Vector3[] basePositions;
    private Vector3[] baseScales;
    private Color[] baseColors;

    private void Awake()
    {
        Cache();
    }

    private void OnEnable()
    {
        // Автозапуск: дымка не требует вызова из геймплея.
        if (basePositions == null)
            Cache();
    }

    private void Cache()
    {
        if (puffs == null || puffs.Length == 0)
            return;

        offsets = new float[puffs.Length];
        phases = new float[puffs.Length];
        basePositions = new Vector3[puffs.Length];
        baseScales = new Vector3[puffs.Length];
        baseColors = new Color[puffs.Length];

        for (int i = 0; i < puffs.Length; i++)
        {
            SpriteRenderer puff = puffs[i];
            if (puff == null)
                continue;

            basePositions[i] = puff.transform.localPosition;
            baseScales[i] = puff.transform.localScale;
            baseColors[i] = puff.color;
            offsets[i] = Random.Range(0f, riseHeight);
            phases[i] = Random.Range(0f, Mathf.PI * 2f);
        }
    }

    private void Update()
    {
        if (puffs == null || basePositions == null)
            return;

        float time = Time.time;

        for (int i = 0; i < puffs.Length; i++)
        {
            SpriteRenderer puff = puffs[i];
            if (puff == null)
                continue;

            float rise = Mathf.Repeat(offsets[i] + time * riseSpeed, riseHeight);
            float life = rise / riseHeight;

            Vector3 position = basePositions[i] + Vector3.up * rise;
            position.x += Mathf.Sin(time * 0.4f + phases[i]) * 0.12f;
            puff.transform.localPosition = position;

            float breath = 1f + Mathf.Sin(time * breathHz * Mathf.PI * 2f + phases[i]) * scaleBreath;
            puff.transform.localScale = baseScales[i] * breath;

            // Плавное появление и растворение: у краёв цикла дымка прозрачная, в середине плотная.
            float envelope = Mathf.Sin(life * Mathf.PI);
            Color color = baseColors[i];
            color.a = baseColors[i].a * maxAlpha * Mathf.Clamp01(envelope);
            puff.color = color;
        }
    }
}
