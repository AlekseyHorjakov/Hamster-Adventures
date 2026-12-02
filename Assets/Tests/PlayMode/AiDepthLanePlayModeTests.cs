using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// T-0049: противники по двум осям (GD-016). Сначала выравнивается линия глубины
/// (<see cref="DepthLaneNavigator"/> / <c>Hitbox.IsOnBattleLine</c>), только потом
/// подход по X и укус; в Platformer поведение прежнее.
/// Сцены не правятся (GD-018) — противник и цель создаются в рантайме.
/// </summary>
public sealed class AiDepthLanePlayModeTests
{
    private const float ArenaX = 5000f;
    private const float ArenaDepth = 2.7f;

    private static Type TypeOf(string name)
    {
        return AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType(name, false))
            .FirstOrDefault(type => type != null);
    }

    /// <summary>Математика боевой линии: допуск 0.55, знак выравнивания, clamp полосы.</summary>
    [Test]
    public void DepthLaneNavigator_LineAndBandMath()
    {
        Type navigator = TypeOf("DepthLaneNavigator");
        Assert.IsNotNull(navigator, "тип DepthLaneNavigator найден");

        MethodInfo onLine = navigator.GetMethod("IsOnLine");
        MethodInfo align = navigator.GetMethod("AlignDirection");
        MethodInfo clamp = navigator.GetMethod("ClampDepth");

        Assert.IsTrue((bool)onLine.Invoke(null, new object[] { 1f, 1.4f, 0.55f }), "Δy=0.4 — на линии");
        Assert.IsFalse((bool)onLine.Invoke(null, new object[] { 1f, 1.9f, 0.55f }), "Δy=0.9 — вне линии");

        Assert.AreEqual(0f, (float)align.Invoke(null, new object[] { 1f, 1.2f, 0.55f }), 0.001f,
            "цель в допуске — выравнивание не нужно");
        Assert.AreEqual(-1f, (float)align.Invoke(null, new object[] { 2f, 0.5f, 0.55f }), 0.001f,
            "цель ближе к камере — идём вниз по глубине");
        Assert.AreEqual(1f, (float)align.Invoke(null, new object[] { 0.5f, 2f, 0.55f }), 0.001f,
            "цель дальше — идём вверх по глубине");

        Assert.AreEqual(0f, (float)clamp.Invoke(null, new object[] { -1f, 0f, 2.7f }), 0.001f,
            "глубина не ниже базовой линии");
        Assert.AreEqual(2.7f, (float)clamp.Invoke(null, new object[] { 9f, 0f, 2.7f }), 0.001f,
            "глубина не выше дальнего края");
    }

    /// <summary>Гиена сначала выравнивает глубину, не подходя по X, и только потом идёт на сближение.</summary>
    [UnityTest]
    public IEnumerator HyenaAI_AlignsDepthFirst_ThenApproachesByX()
    {
        HeroProbe hero = CreateHero("AiTarget", new Vector2(ArenaX + 3f, 2.0f));
        HyenaProbe hyena = CreateHyena("AiHyena", new Vector2(ArenaX, 0.2f));

        yield return null;

        hyena.SetDepthLane(true, 0f, ArenaDepth);

        float startDistanceX = Mathf.Abs(hyena.Position.x - hero.Position.x);
        float startDistanceY = Mathf.Abs(hyena.Position.y - hero.Position.y);
        Assert.Greater(startDistanceY, 1.2f, "старт вне линии глубины");

        // Фаза выравнивания: глубина сокращается, X почти не меняется.
        yield return new WaitForSecondsRealtime(0.25f);

        float midDistanceY = Mathf.Abs(hyena.Position.y - hero.Position.y);
        float midDistanceX = Mathf.Abs(hyena.Position.x - hero.Position.x);

        Debug.Log($"[AiDepthTest] середина выравнивания: Δy {startDistanceY:F2} -> {midDistanceY:F2}, Δx {midDistanceX:F2}");

        Assert.Less(midDistanceY, startDistanceY - 0.3f, "глубина сокращается на выравнивании");
        Assert.AreEqual(startDistanceX, midDistanceX, 0.6f, "по X гиена ещё не подходила");

        // Фаза сближения: линия выровнена, начинается подход по X.
        yield return new WaitForSecondsRealtime(1.4f);

        float endDistanceY = Mathf.Abs(hyena.Position.y - hero.Position.y);
        float endDistanceX = Mathf.Abs(hyena.Position.x - hero.Position.x);

        Debug.Log($"[AiDepthTest] итог: Δy {endDistanceY:F2}, Δx {endDistanceX:F2}");
        Assert.LessOrEqual(endDistanceY, 0.6f, "линия глубины выровнена (допуск 0.55)");
        Assert.IsTrue(hyena.IsOnBattleLine(hero.Root.transform), "IsOnBattleLine подтверждает линию");
        Assert.Less(endDistanceX, startDistanceX - 0.5f, "после выравнивания гиена подходит по X");

        UnityEngine.Object.Destroy(hero.Root);
        UnityEngine.Object.Destroy(hyena.Root);
    }

    /// <summary>Порог боевой линии у гиены: 0.4 — линия, 0.9 — нет.</summary>
    [UnityTest]
    public IEnumerator HyenaAI_ReportsBattleLine_ByTolerance()
    {
        GameObject onLine = CreateMarker("OnLine", new Vector2(ArenaX, 1f));
        GameObject offLine = CreateMarker("OffLine", new Vector2(ArenaX, 2.4f));
        HyenaProbe hyena = CreateHyena("LineHyena", new Vector2(ArenaX, 0.6f));

        yield return null;

        hyena.SetDepthLane(true, 0f, ArenaDepth);

        Assert.IsTrue(hyena.IsOnBattleLine(onLine.transform), "Δy=0.4 — на линии");
        Assert.IsFalse(hyena.IsOnBattleLine(offLine.transform), "Δy=1.8 — вне линии");
        Assert.IsTrue(hyena.DepthLaneEnabled, "боевая плоскость включена");

        UnityEngine.Object.Destroy(onLine);
        UnityEngine.Object.Destroy(offLine);
        UnityEngine.Object.Destroy(hyena.Root);
    }

    /// <summary>Босс объявляет тот же публичный контракт двухосевого подхода.</summary>
    [Test]
    public void BossController_ExposesDepthLaneContract()
    {
        Type boss = TypeOf("HyenaBossController");
        Assert.IsNotNull(boss, "тип HyenaBossController найден");

        Assert.IsNotNull(boss.GetMethod("SetDepthLane"), "HyenaBossController.SetDepthLane(bool,float,float)");
        Assert.IsNotNull(boss.GetMethod("IsOnBattleLine"), "HyenaBossController.IsOnBattleLine(Transform)");
        Assert.IsNotNull(boss.GetProperty("DepthLaneEnabled"), "HyenaBossController.DepthLaneEnabled");
    }

    // ---------------------------------------------------------------- helpers

    private sealed class HyenaProbe
    {
        public GameObject Root;
        public Component Ai;

        public Vector2 Position => Root.transform.position;

        public bool DepthLaneEnabled => (bool)Ai.GetType().GetProperty("DepthLaneEnabled").GetValue(Ai);

        public void SetDepthLane(bool active, float baseY, float depth)
        {
            Ai.GetType().GetMethod("SetDepthLane").Invoke(Ai, new object[] { active, baseY, depth });
        }

        public bool IsOnBattleLine(Transform target)
        {
            return (bool)Ai.GetType().GetMethod("IsOnBattleLine").Invoke(Ai, new object[] { target });
        }
    }

    private sealed class HeroProbe
    {
        public GameObject Root;
        public Vector2 Position => Root.transform.position;
    }

    private static GameObject CreateMarker(string name, Vector2 position)
    {
        var marker = new GameObject(name);
        marker.transform.position = position;
        return marker;
    }

    private static HyenaProbe CreateHyena(string name, Vector2 position)
    {
        Type hyenaType = TypeOf("HyenaAI");
        Assert.IsNotNull(hyenaType, "тип HyenaAI найден");

        var root = new GameObject(name);
        root.SetActive(false);
        root.transform.position = position;

        root.AddComponent<BoxCollider2D>();
        Component ai = root.AddComponent(hyenaType);

        root.SetActive(true);

        return new HyenaProbe { Root = root, Ai = ai };
    }

    private static HeroProbe CreateHero(string name, Vector2 position)
    {
        Type movementType = TypeOf("HamsterMovement");
        Type modeType = TypeOf("MovementMode");
        Assert.IsNotNull(movementType, "тип HamsterMovement найден");
        Assert.IsNotNull(modeType, "тип MovementMode найден");

        var root = new GameObject(name);
        root.SetActive(false);
        root.transform.position = position;

        var visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        visual.AddComponent<SpriteRenderer>();

        var collider = root.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;

        Component movement = root.AddComponent(movementType);
        root.SetActive(true);

        object depthLane = Enum.Parse(modeType, "DepthLane");
        movementType.GetMethod("SetMovementMode").Invoke(movement, new[] { depthLane });
        movementType.GetMethod("ConfigureDepthLane").Invoke(movement, new object[] { 0f, ArenaDepth });
        root.GetComponent<Rigidbody2D>().position = position;

        return new HeroProbe { Root = root };
    }
}
