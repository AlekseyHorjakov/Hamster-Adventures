using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// T-0048: режим арены в CameraFollow (GD-016, GD-020: ширина пола 22 unit).
/// Камера стоит на середине пола, ширина кадра равна ширине арены (за стеной нет пустоты),
/// оба героя остаются в кадре; обычный режим следования не ломается.
/// Сцены не правятся (GD-018) — камера и герои создаются в рантайме.
/// </summary>
public sealed class CameraArenaPlayModeTests
{
    private const float ArenaX = 5000f;
    private const float ArenaHalfWidth = 11f; // GD-020: 22 unit
    private const float ArenaDepth = 2.7f;

    private static Type TypeOf(string name)
    {
        return AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType(name, false))
            .FirstOrDefault(type => type != null);
    }

    /// <summary>Кадр арены: центр на середине пола, оба героя видны, за стеной пустоты нет.</summary>
    [UnityTest]
    public IEnumerator ArenaMode_FixedFrame_KeepsBothHeroesInside_AndNoVoidBehindWall()
    {
        CameraRig camera = CreateCamera();
        GameObject first = CreateHero("ArenaHeroA", new Vector3(ArenaX + 6f, 1.2f, 0f));
        GameObject second = CreateHero("ArenaHeroB", new Vector3(ArenaX + 8f, 2.2f, 0f));

        yield return null;

        camera.Configure(first.transform, second.transform);
        camera.SetArenaFrame(ArenaX - ArenaHalfWidth, ArenaX + ArenaHalfWidth, 0f, ArenaDepth);

        // Даём камере доехать: SmoothDamp в LateUpdate.
        yield return new WaitForSecondsRealtime(0.8f);

        Assert.IsTrue(camera.ArenaMode, "камера в режиме арены");
        Assert.AreEqual(ArenaX, camera.Position.x, 0.25f,
            "кадр стоит на середине арены, а не на середине героев");

        float size = camera.OrthographicSize;
        float aspect = camera.Aspect;
        float visibleWidth = 2f * size * aspect;

        Assert.LessOrEqual(visibleWidth, 2f * ArenaHalfWidth + 1.5f,
            $"за стеной арены нет пустоты: ширина кадра {visibleWidth:F2} против арены {2f * ArenaHalfWidth}");

        Vector3 firstView = camera.Camera.WorldToViewportPoint(first.transform.position);
        Vector3 secondView = camera.Camera.WorldToViewportPoint(second.transform.position);
        Assert.IsTrue(IsInside(firstView), $"первый герой в кадре (viewport {firstView})");
        Assert.IsTrue(IsInside(secondView), $"второй герой в кадре (viewport {secondView})");

        float minY = camera.Position.y - size;
        float maxY = camera.Position.y + size;
        Assert.LessOrEqual(minY, 0f, "базовая линия пола видна в кадре");
        Assert.GreaterOrEqual(maxY, ArenaDepth, "полоса пола целиком попадает в кадр");
        Assert.Less(Mathf.Abs(camera.Position.x - ArenaX), size * aspect,
            "кадр целиком накрывает пол арены");

        UnityEngine.Object.Destroy(first);
        UnityEngine.Object.Destroy(second);
        UnityEngine.Object.Destroy(camera.Root);
    }

    /// <summary>Выход из режима арены возвращает обычное следование за героями.</summary>
    [UnityTest]
    public IEnumerator ArenaMode_Cleared_ReturnsToFollowingHeroes()
    {
        CameraRig camera = CreateCamera();
        GameObject hero = CreateHero("FreeHero", new Vector3(ArenaX + 4f, 1f, 0f));

        yield return null;

        camera.Configure(hero.transform, null);
        camera.SetArenaFrame(ArenaX - ArenaHalfWidth, ArenaX + ArenaHalfWidth, 0f, ArenaDepth);
        yield return new WaitForSecondsRealtime(0.4f);

        camera.ClearArenaMode();
        yield return new WaitForSecondsRealtime(0.8f);

        Assert.IsFalse(camera.ArenaMode, "режим арены выключен");
        Assert.AreEqual(hero.transform.position.x, camera.Position.x, 0.4f,
            "камера снова следует за героем");

        UnityEngine.Object.Destroy(hero);
        UnityEngine.Object.Destroy(camera.Root);
    }

    // ---------------------------------------------------------------- helpers

    private sealed class CameraRig
    {
        public GameObject Root;
        public Component Follow;
        public Camera Camera;

        public bool ArenaMode => (bool)Follow.GetType().GetProperty("ArenaMode").GetValue(Follow);
        public Vector3 Position => Root.transform.position;
        public float OrthographicSize => Camera.orthographicSize;
        public float Aspect => Camera.aspect;

        public void Configure(Transform first, Transform second)
        {
            Follow.GetType().GetField("hamster", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(Follow, first);
            Follow.GetType().GetField("hamsterGirl", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(Follow, second);
        }

        public void SetArenaFrame(float minX, float maxX, float baseY, float depth)
        {
            Follow.GetType().GetMethod("SetArenaFrame").Invoke(Follow,
                new object[] { minX, maxX, baseY, depth });
        }

        public void ClearArenaMode()
        {
            Follow.GetType().GetMethod("ClearArenaMode").Invoke(Follow, null);
        }
    }

    private static CameraRig CreateCamera()
    {
        Type followType = TypeOf("CameraFollow");
        Assert.IsNotNull(followType, "тип CameraFollow найден");

        var root = new GameObject("ArenaCameraProbe");
        Camera camera = root.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 10f;
        root.transform.position = new Vector3(ArenaX, 2f, -10f);

        Component follow = root.AddComponent(followType);

        return new CameraRig { Root = root, Follow = follow, Camera = camera };
    }

    private static GameObject CreateHero(string name, Vector3 position)
    {
        var hero = new GameObject(name);
        hero.transform.position = position;
        return hero;
    }

    private static bool IsInside(Vector3 viewport)
    {
        return viewport.x > 0f && viewport.x < 1f && viewport.y > 0f && viewport.y < 1f;
    }
}
