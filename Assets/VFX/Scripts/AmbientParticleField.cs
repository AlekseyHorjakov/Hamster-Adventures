using UnityEngine;

/// <summary>
/// Универсальное поле ambient-частиц: пыль, мотыльки, летящие листья.
/// Работает без ParticleSystem — сами спрайты плавают внутри прямоугольной области,
/// выходят за край и возвращаются с другой стороны. Цикл бесконечный, запуск автоматический.
/// Слой задаётся в префабе (Ground), поэтому частицы всегда под персонажем.
/// </summary>
[DisallowMultipleComponent]
public sealed class AmbientParticleField : MonoBehaviour
{
    [Header("Частицы")]
    [Tooltip("Спрайты-частицы; если несколько, каждая частица берёт случайный")]
    [SerializeField] private SpriteRenderer[] particles;

    [Header("Область")]
    [Tooltip("Полуразмер области по X, в юнитах")]
    [SerializeField] private float areaHalfWidth = 8f;
    [Tooltip("Полуразмер области по Y, в юнитах")]
    [SerializeField] private float areaHalfHeight = 4f;

    [Header("Движение")]
    [Tooltip("Базовая скорость дрейфа в юнитах в секунду")]
    [SerializeField] private Vector2 drift = new Vector2(0.35f, 0.12f);
    [Tooltip("Разброс скорости по каждой оси")]
    [SerializeField] private float driftJitter = 0.2f;
    [Tooltip("Амплитуда покачивания, юниты")]
    [SerializeField] private float swayAmplitude = 0.25f;
    [Tooltip("Частота покачивания, Гц")]
    [SerializeField] private float swayFrequency = 0.5f;

    [Header("Вид")]
    [Tooltip("Минимальный и максимальный масштаб частицы")]
    [SerializeField] private Vector2 scaleRange = new Vector2(0.12f, 0.28f);
    [Tooltip("Скорость вращения, градусов в секунду")]
    [SerializeField] private float spin = 18f;
    [Tooltip("Нижняя граница прозрачности")]
    [SerializeField, Range(0f, 1f)] private float minAlpha = 0.15f;
    [Tooltip("Верхняя граница прозрачности")]
    [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.55f;
    [Tooltip("Частота мерцания альфы, Гц")]
    [SerializeField] private float alphaPulseHz = 0.35f;

    private Vector3[] positions;
    private Vector2[] velocities;
    private float[] phases;
    private float[] alphas;
    private float[] spins;
    private float[] baseScale;
    private float[] swayPhase;

    private void Awake()
    {
        BuildState();
    }

    private void OnEnable()
    {
        // Автозапуск: префаб можно просто положить в комнату, скрипт ничего не ждёт.
        if (positions == null || positions.Length == 0)
            BuildState();
    }

    private void BuildState()
    {
        if (particles == null || particles.Length == 0)
            return;

        int count = particles.Length;
        positions = new Vector3[count];
        velocities = new Vector2[count];
        phases = new float[count];
        alphas = new float[count];
        spins = new float[count];
        baseScale = new float[count];
        swayPhase = new float[count];

        for (int i = 0; i < count; i++)
        {
            SpriteRenderer particle = particles[i];
            if (particle == null)
                continue;

            positions[i] = new Vector3(
                Random.Range(-areaHalfWidth, areaHalfWidth),
                Random.Range(-areaHalfHeight, areaHalfHeight),
                0f);

            velocities[i] = drift + new Vector2(
                Random.Range(-driftJitter, driftJitter),
                Random.Range(-driftJitter, driftJitter));

            phases[i] = Random.Range(0f, Mathf.PI * 2f);
            swayPhase[i] = Random.Range(0f, Mathf.PI * 2f);
            alphas[i] = Random.Range(minAlpha, maxAlpha);
            spins[i] = Random.Range(-spin, spin);

            baseScale[i] = Random.Range(scaleRange.x, scaleRange.y);
            particle.transform.localScale = Vector3.one * baseScale[i];
            particle.transform.localPosition = positions[i];
        }
    }

    private void Update()
    {
        if (particles == null || positions == null)
            return;

        float dt = Time.deltaTime;

        for (int i = 0; i < particles.Length; i++)
        {
            SpriteRenderer particle = particles[i];
            if (particle == null)
                continue;

            Vector3 position = positions[i];
            position += (Vector3)(velocities[i] * dt);

            float sway = Mathf.Sin(Time.time * swayFrequency * Mathf.PI * 2f + swayPhase[i]) * swayAmplitude * dt;
            position.y += sway;

            // Бесшовный переход через край области: частица не «вылетает» из кадра.
            if (position.x > areaHalfWidth)
                position.x -= areaHalfWidth * 2f;
            else if (position.x < -areaHalfWidth)
                position.x += areaHalfWidth * 2f;

            if (position.y > areaHalfHeight)
                position.y -= areaHalfHeight * 2f;
            else if (position.y < -areaHalfHeight)
                position.y += areaHalfHeight * 2f;

            positions[i] = position;
            particle.transform.localPosition = position;
            particle.transform.localRotation = Quaternion.Euler(0f, 0f, (spins[i] * Time.time) % 360f);

            Color color = particle.color;
            color.a = Mathf.Lerp(minAlpha, alphas[i], 0.5f + 0.5f * Mathf.Sin(Time.time * alphaPulseHz * Mathf.PI * 2f + phases[i]));
            particle.color = color;
        }
    }
}
