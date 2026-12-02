using UnityEngine;

/// <summary>
/// Общая математика боевой плоскости (GD-016) для противников: линия глубины,
/// шаг выравнивания и clamp внутри полосы арены. Вынесено отдельно, чтобы
/// гиена (<see cref="HyenaAI"/>), босс (<c>HyenaBossController</c>) и боевая линия
/// <see cref="Hitbox"/> считали глубину одинаково, а не каждый по-своему.
/// </summary>
public static class DepthLaneNavigator
{
    /// <summary>Допуск боевой линии по умолчанию (совпадает с HitData.depthTolerance).</summary>
    public const float DefaultTolerance = 0.55f;

    /// <summary>Стоит ли цель на линии глубины атакующего.</summary>
    public static bool IsOnLine(float attackerY, float targetY, float tolerance)
    {
        return Mathf.Abs(targetY - attackerY) <= Mathf.Max(0.01f, tolerance);
    }

    /// <summary>
    /// Направление выравнивания по глубине: −1/0/+1. Ноль — цель уже на линии,
    /// можно подходить по X и бить.
    /// </summary>
    public static float AlignDirection(float attackerY, float targetY, float tolerance)
    {
        float delta = targetY - attackerY;

        if (Mathf.Abs(delta) <= Mathf.Max(0.01f, tolerance))
            return 0f;

        // Останавливаемся чуть раньше линии, чтобы не перебегать её каждый кадр.
        float braking = Mathf.Max(0.05f, tolerance * 0.5f);
        if (Mathf.Abs(delta) <= braking)
            return 0f;

        return Mathf.Sign(delta);
    }

    /// <summary>Держит координату глубины внутри полосы [baseY, baseY + depth].</summary>
    public static float ClampDepth(float y, float baseY, float depth)
    {
        return Mathf.Clamp(y, baseY, baseY + Mathf.Max(0.1f, depth));
    }

    /// <summary>Точка внутри полосы глубины.</summary>
    public static bool IsInsideDepth(float y, float baseY, float depth)
    {
        return y >= baseY && y <= baseY + Mathf.Max(0.1f, depth);
    }
}
