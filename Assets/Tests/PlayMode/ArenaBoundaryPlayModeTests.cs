using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// T-0047: границы пола арены (GD-016). Прямоугольник (minX/maxX/baseY/depth):
/// clamp по X и по глубине, события OnArenaEnter / OnArenaClear для волн.
/// Сцены не правятся (GD-018): арена и герой собираются в рантайме.
/// </summary>
public sealed class ArenaBoundaryPlayModeTests
{
    private const float ArenaX = 5000f;
    private const float ArenaHalfWidth = 5f;
    private const float ArenaDepth = 2.7f;

    private static Type TypeOf(string name)
    {
        return AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType(name, false))
            .FirstOrDefault(type => type != null);
    }

    /// <summary>Вход героя: событие, установка полосы глубины и clamp по глубине и X.</summary>
    [UnityTest]
    public IEnumerator Arena_ClampsPlayerToFloor_AndRaisesEnterEvent()
    {
        int enters = 0;
        int clears = 0;
        ArenaRig arena = CreateArena(collider2D => enters++, () => clears++);
        HeroRig hero = CreateDepthLaneHero(new Vector2(ArenaX, 1.2f));

        arena.Register(hero.Movement);
        yield return null;

        Assert.IsTrue(arena.HasPlayers, "герой учтён на арене");
        Assert.AreEqual(1, enters, "OnArenaEnter вызван один раз");
        Assert.AreEqual(0, clears, "OnArenaClear ещё не вызывался");

        // Глубина: тело не может уйти выше полосы арены.
        hero.Body.position = new Vector2(ArenaX, 6f);
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Assert.LessOrEqual(hero.Body.position.y, ArenaDepth + 0.02f, "глубина зажата дальним краем пола");
        Assert.GreaterOrEqual(hero.Body.position.y, -0.02f, "глубина зажата базовой линией пола");

        // X: быстрый бег к правому краю не выносит героя за пределы пола.
        hero.Body.position = new Vector2(ArenaX + ArenaHalfWidth - 0.1f, 1f);
        hero.Body.linearVelocity = new Vector2(20f, 0f);
        for (int step = 0; step < 6; step++)
            yield return new WaitForFixedUpdate();

        Assert.LessOrEqual(hero.Body.position.x, ArenaX + ArenaHalfWidth - 0.3f,
            "герой не выходит за правый край арены");
        Assert.IsTrue(arena.HasPlayers, "герой всё ещё на арене");

        // Выход: уводим героя далеко за край — арена освобождается.
        hero.Body.position = new Vector2(ArenaX + ArenaHalfWidth + 5f, 1f);
        hero.Root.transform.position = hero.Body.position;
        Physics2D.SyncTransforms();
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();

        Debug.Log($"[ArenaTest] hero={hero.Body.position} tracked={arena.PlayerCount} enters={enters} clears={clears} hasPlayers={arena.HasPlayers}");

        Assert.IsFalse(arena.HasPlayers, "герой ушёл с арены");
        Assert.AreEqual(1, clears, "OnArenaClear вызван после ухода последнего героя");

        UnityEngine.Object.Destroy(hero.Root);
        UnityEngine.Object.Destroy(arena.Root);
    }

    /// <summary>ClampToFloor не выпускает точку за пределы прямоугольника.</summary>
    [Test]
    public void Arena_ClampToFloor_KeepsPointInsideFloor()
    {
        ArenaRig arena = CreateArena(null, null);
        try
        {
            Vector2 below = arena.Clamp(new Vector2(ArenaX, -4f));
            Vector2 above = arena.Clamp(new Vector2(ArenaX, 10f));
            Vector2 left = arena.Clamp(new Vector2(ArenaX - 20f, 1f));
            Vector2 right = arena.Clamp(new Vector2(ArenaX + 20f, 1f));

            Assert.AreEqual(0f, below.y, 0.001f, "глубина не ниже базовой линии");
            Assert.AreEqual(ArenaDepth, above.y, 0.001f, "глубина не выше дальнего края");
            Assert.GreaterOrEqual(left.x, ArenaX - ArenaHalfWidth, "точка не левее арены");
            Assert.LessOrEqual(right.x, ArenaX + ArenaHalfWidth, "точка не правее арены");
            Assert.IsFalse(arena.Contains(new Vector2(ArenaX, ArenaDepth + 1f)), "точка выше пола — вне арены");
            Assert.IsTrue(arena.Contains(new Vector2(ArenaX, ArenaDepth * 0.5f)), "точка на полу — внутри арены");
        }
        finally
        {
            UnityEngine.Object.Destroy(arena.Root);
        }
    }

    /// <summary>Герой, попавший в полосу по X, учитывается автоматическим сканированием.</summary>
    [UnityTest]
    public IEnumerator Arena_AutoTracksHeroInsideBounds()
    {
        int enters = 0;
        ArenaRig arena = CreateArena(_ => enters++, null);
        HeroRig hero = CreateDepthLaneHero(new Vector2(ArenaX, 1f));

        // Сканирование арены идёт раз в 0.5 с — ждём два интервала.
        yield return new WaitForSecondsRealtime(1.2f);

        Assert.AreEqual(1, enters, "OnArenaEnter сработал при автоматическом сканировании");
        Assert.IsTrue(arena.HasPlayers, "герой внутри арены учтён без ручной регистрации");

        UnityEngine.Object.Destroy(hero.Root);
        UnityEngine.Object.Destroy(arena.Root);
    }

    // ---------------------------------------------------------------- helpers

    private sealed class ArenaRig
    {
        public GameObject Root;
        public Component Arena;
        public Action<object> Register;
        public Func<Vector2, Vector2> Clamp;
        public Func<Vector2, bool> Contains;

        public bool HasPlayers => (bool)Arena.GetType().GetProperty("HasPlayers").GetValue(Arena);
        public int PlayerCount => (int)Arena.GetType().GetProperty("PlayerCount").GetValue(Arena);
    }

    private sealed class HeroRig
    {
        public GameObject Root;
        public Component Movement;
        public Rigidbody2D Body;
    }

    private static ArenaRig CreateArena(Action<Collider2D> onEnter, Action onClear)
    {
        Type arenaType = TypeOf("ArenaBoundary");
        Assert.IsNotNull(arenaType, "тип ArenaBoundary найден");

        var root = new GameObject("ArenaProbe");
        Component arena = root.AddComponent(arenaType);

        arenaType.GetMethod("Configure").Invoke(arena,
            new object[] { ArenaX - ArenaHalfWidth, ArenaX + ArenaHalfWidth, 0f, ArenaDepth });

        EventInfo enterEvent = arenaType.GetEvent("OnArenaEnter");
        EventInfo clearEvent = arenaType.GetEvent("OnArenaClear");
        Assert.IsNotNull(enterEvent, "событие OnArenaEnter есть");
        Assert.IsNotNull(clearEvent, "событие OnArenaClear есть");

        if (onEnter != null)
            enterEvent.AddEventHandler(arena, onEnter);
        if (onClear != null)
            clearEvent.AddEventHandler(arena, onClear);

        MethodInfo register = arenaType.GetMethod("RegisterPlayer");
        MethodInfo clamp = arenaType.GetMethod("ClampToFloor");
        MethodInfo contains = arenaType.GetMethod("Contains");

        return new ArenaRig
        {
            Root = root,
            Arena = arena,
            Register = movement => register.Invoke(arena, new[] { movement }),
            Clamp = position => (Vector2)clamp.Invoke(arena, new object[] { position }),
            Contains = position => (bool)contains.Invoke(arena, new object[] { position })
        };
    }

    private static HeroRig CreateDepthLaneHero(Vector2 position)
    {
        Type movementType = TypeOf("HamsterMovement");
        Type modeType = TypeOf("MovementMode");
        Assert.IsNotNull(movementType, "тип HamsterMovement найден");
        Assert.IsNotNull(modeType, "тип MovementMode найден");

        var root = new GameObject("ArenaHeroProbe");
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

        Rigidbody2D body = root.GetComponent<Rigidbody2D>();
        body.position = position;

        return new HeroRig { Root = root, Movement = movement, Body = body };
    }
}
