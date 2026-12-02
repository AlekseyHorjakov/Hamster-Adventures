using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// T-0052: смоук-тест пилотной арены <c>Assets/Scenes/Arena_Pilot.unity</c>.
/// Проверяется фактическая сцена, а не рантайм-сборка «на месте»:
/// 2 героя живы и стоят на полу в режиме DepthLane, 4 гиены получают DepthLane,
/// границы арены держат героя, волны стартуют по очереди, ворота держатся до последней волны.
///
/// Ассамблея тестов не ссылается на Assembly-CSharp (asmdef с пустыми references),
/// поэтому типы берутся через AppDomain, как в остальных PlayMode-тестах проекта.
/// </summary>
public sealed class ArenaPilotSmokeTests
{
    private const string SceneName = "Arena_Pilot";

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        // Кооп: в сцене два героя, режим сессии мог остаться от предыдущего теста.
        Type gameSession = TypeOf("GameSession");
        Type gameMode = TypeOf("GameMode");
        Assert.IsNotNull(gameSession, "тип GameSession найден");
        Assert.IsNotNull(gameMode, "тип GameMode найден");

        gameSession.GetMethod("SetMode", BindingFlags.Public | BindingFlags.Static)
            ?.Invoke(null, new[] { Enum.Parse(gameMode, "Coop") });

        AsyncOperation load = SceneManager.LoadSceneAsync(SceneName);
        Assert.IsNotNull(load, "сцена " + SceneName + " есть в Build Settings");
        while (load != null && !load.isDone)
            yield return null;

        yield return null;
        yield return new WaitForSecondsRealtime(0.5f);
    }

    /// <summary>Два героя в DepthLane стоят на полу, камера в режиме арены, пол 22 unit.</summary>
    [UnityTest]
    public IEnumerator Arena_TwoHeroesOnFloor_DepthLane_CameraArenaMode()
    {
        Component[] players = FindComponents("HamsterMovement");
        Component[] active = players.Where(p => p != null && p.gameObject.activeInHierarchy).ToArray();
        Assert.AreEqual(2, active.Length, "на арене два активных героя");

        Component boundary = FindComponents("ArenaBoundary").FirstOrDefault();
        Assert.IsNotNull(boundary, "ArenaBoundary в сцене");
        Assert.AreEqual(-11f, (float)Prop(boundary, "MinX"), 0.01f, "левый край пола −11");
        Assert.AreEqual(11f, (float)Prop(boundary, "MaxX"), 0.01f, "правый край пола +11");
        Assert.AreEqual(0f, (float)Prop(boundary, "BaseY"), 0.01f, "базовая линия пола Y0 = 0");
        Assert.AreEqual(2.5f, (float)Prop(boundary, "Depth"), 0.01f, "глубина полосы 2.5");
        Assert.AreEqual(22f, (float)Prop(boundary, "MaxX") - (float)Prop(boundary, "MinX"), 0.01f, "ширина арены 22 unit (GD-020)");

        foreach (Component player in active)
        {
            object mode = Prop(player, "Mode");
            Assert.AreEqual("DepthLane", mode?.ToString(), player.name + " в режиме DepthLane");

            HealthFacts health = HealthOf(player);
            Assert.IsNotNull(health.Component, player.name + ": Health найден");
            Assert.IsTrue(health.Alive, player.name + " жив");
            Assert.GreaterOrEqual(health.FeetY, -0.05f, player.name + " не провалился ниже пола");
            Assert.LessOrEqual(health.FeetY, 2.55f, player.name + " не выше последней полосы пола");
        }

        Camera camera = Camera.main;
        Assert.IsNotNull(camera, "камера в сцене");
        Component follow = FindComponents("CameraFollow").FirstOrDefault();
        Assert.IsNotNull(follow, "CameraFollow в сцене");
        Assert.IsTrue((bool)Prop(follow, "ArenaMode"), "камера в режиме арены (GD-020)");

        float width = camera.orthographicSize * 2f * camera.aspect;
        Assert.GreaterOrEqual(width, 22f, "кадр камеры накрывает всю арену 22 unit, ширина кадра " + width.ToString("F2"));

        foreach (Component player in active)
        {
            Vector3 view = camera.WorldToViewportPoint(player.transform.position);
            Assert.IsTrue(view.x > 0f && view.x < 1f && view.y > 0f && view.y < 1f,
                player.name + " в кадре камеры арены");
        }

        Debug.Log($"[ArenaSmoke] heroes={active.Length} camera={camera.transform.position} ortho={camera.orthographicSize:F2} " +
                  $"width={width:F2} arena=(−11…11)");
        yield return null;
    }

    /// <summary>4 гиены в DepthLane с фильтром боевой линии и DepthSorter; первая волна стартует автоматически.</summary>
    [UnityTest]
    public IEnumerator Arena_HyenasDepthLane_AndEncounterWavesStart()
    {
        Component encounter = FindComponents("EncounterController").FirstOrDefault();
        Assert.IsNotNull(encounter, "EncounterController в сцене");
        Assert.IsTrue((bool)Prop(encounter, "UsesWaves"), "бой идёт волнами");
        Assert.AreEqual(2, (int)Prop(encounter, "WaveCount"), "две волны");

        Component[] hyenas = FindComponents("HyenaAI", FindObjectsInactive.Include);
        Assert.AreEqual(4, hyenas.Length, "на арене 4 гиены");
        foreach (Component hyena in hyenas)
        {
            Assert.IsTrue((bool)Prop(hyena, "DepthLaneEnabled"), hyena.name + ": DepthLane включён");
            Component sorter = hyena.GetComponent(TypeOf("DepthSorter"));
            Assert.IsNotNull(sorter, hyena.name + ": DepthSorter есть");
            Assert.IsTrue((bool)Prop(sorter, "DepthLaneActive"), hyena.name + ": сортировка по глубине активна");
        }

        // Встреча стартует по входу героя в полосу арены: ждём первый Update.
        yield return new WaitForSecondsRealtime(0.8f);
        LogEncounterState(encounter);
        Assert.AreEqual(0, (int)Prop(encounter, "CurrentWave"), "стартовала первая волна");

        Component waveOneA = hyenas.FirstOrDefault(h => h.name == "Hyena_01");
        Component waveOneB = hyenas.FirstOrDefault(h => h.name == "Hyena_02");
        Component waveTwoA = hyenas.FirstOrDefault(h => h.name == "Hyena_03");
        Assert.IsNotNull(waveOneA, "Hyena_01 найдена");
        Assert.IsNotNull(waveOneB, "Hyena_02 найдена");
        Assert.IsNotNull(waveTwoA, "Hyena_03 найдена");
        Assert.IsTrue(waveOneA.gameObject.activeInHierarchy, "гиена первой волны активна");
        Assert.IsTrue(waveOneB.gameObject.activeInHierarchy, "вторая гиена первой волны активна");
        Assert.IsFalse(waveTwoA.gameObject.activeInHierarchy, "гиена второй волны ждёт");

        AssertGates(true, "ворота закрыты во время боя");

        // Каждая гиена держится полосы глубины арены.
        foreach (Component hyena in new[] { waveOneA, waveOneB })
        {
            float y = hyena.transform.position.y;
            Assert.GreaterOrEqual(y, -2.1f, hyena.name + ": не ушла ниже пола");
            Assert.LessOrEqual(y, 4.6f, hyena.name + ": не ушла выше полосы");
        }

        Debug.Log("[ArenaSmoke] волна 1 активна, ворота закрыты, гиены в DepthLane");
        yield return null;
    }

    /// <summary>Зачистка волн: вторая волна после первой, ворота открываются только после последней.</summary>
    [UnityTest]
    public IEnumerator Arena_WavesAdvance_AndGatesOpenOnlyAfterLastWave()
    {
        Component encounter = FindComponents("EncounterController").FirstOrDefault();
        Assert.IsNotNull(encounter, "EncounterController в сцене");

        yield return new WaitForSecondsRealtime(0.8f);
        LogEncounterState(encounter);
        Assert.AreEqual(0, (int)Prop(encounter, "CurrentWave"), "первая волна");

        KillEnemy("Hyena_01");
        KillEnemy("Hyena_02");
        yield return new WaitForSecondsRealtime(2.0f);

        Assert.AreEqual(1, (int)Prop(encounter, "CurrentWave"), "после зачистки первой волны стартовала вторая");
        AssertGates(true, "ворота ещё закрыты — бой не окончен");
        Assert.IsFalse((bool)Prop(encounter, "IsCleared"), "встреча не засчитана до последней волны");

        GameObject waveTwo = FindObject("Hyena_03");
        Assert.IsNotNull(waveTwo, "Hyena_03 существует");
        Assert.IsTrue(waveTwo.activeSelf, "гиены второй волны активны");

        KillEnemy("Hyena_03");
        KillEnemy("Hyena_04");
        yield return new WaitForSecondsRealtime(1.0f);

        Assert.IsTrue((bool)Prop(encounter, "IsCleared"), "после последней волны встреча засчитана");
        AssertGates(false, "ворота открыты после последней волны");
        yield return null;
    }

    /// <summary>Границы держат героя: быстрый бег и уход по глубине не выносят за пол.</summary>
    [UnityTest]
    public IEnumerator Arena_BoundaryKeepsHeroOnFloor()
    {
        Component hero = FindComponents("HamsterMovement").FirstOrDefault(p => p.name == "Hamster");
        Assert.IsNotNull(hero, "Хомяк найден");

        Rigidbody2D body = hero.GetComponent<Rigidbody2D>();
        Assert.IsNotNull(body, "у героя есть Rigidbody2D");

        // Быстрый бег вправо: арена не выпускает за правый край.
        body.position = new Vector2(10.2f, 1.0f);
        body.linearVelocity = new Vector2(30f, 0f);
        for (int i = 0; i < 12; i++)
            yield return new WaitForFixedUpdate();

        Assert.LessOrEqual(body.position.x, 10.75f, "герой не выходит за правый край арены");
        Assert.GreaterOrEqual(body.position.x, -10.75f, "герой не выходит за левый край арены");

        // Глубина: попытка уйти выше полосы зажимается.
        body.position = new Vector2(0f, 6f);
        for (int i = 0; i < 8; i++)
            yield return new WaitForFixedUpdate();

        Assert.LessOrEqual(body.position.y, 2.55f, "глубина зажата дальней полосой пола");
        Assert.GreaterOrEqual(body.position.y, -0.05f, "глубина зажата базовой линией пола");

        Debug.Log($"[ArenaSmoke] after clamp hero={body.position} (арена −11…11 / 0…2.5)");
    }

    // ---------------------------------------------------------------- helpers

    private static void AssertGates(bool expectedActive, string message)
    {
        foreach (string gateName in new[] { "Gate_West", "Gate_East" })
        {
            GameObject gate = FindObject(gateName);
            Assert.IsNotNull(gate, gateName + " существует в сцене");
            Assert.AreEqual(expectedActive, gate.activeSelf, message + " (" + gateName + ")");
        }
    }

    private static void LogEncounterState(Component encounter)
    {
        var gates = new[] { FindObject("Gate_West"), FindObject("Gate_East") };
        string gateState = string.Join(", ", gates.Select(g => g == null ? "NULL" : g.name + " active=" + g.activeSelf));
        string hyenaState = string.Join(", ", new[] { "Hyena_01", "Hyena_02", "Hyena_03", "Hyena_04" }
            .Select(n => FindObject(n)).Select(g => g == null ? "NULL" : g.name + "=" + g.activeSelf));
        Debug.Log($"[ArenaSmoke] encounter wave={(int)Prop(encounter, "CurrentWave")} cleared={(bool)Prop(encounter, "IsCleared")} " +
                  $"waves={(int)Prop(encounter, "WaveCount")} | gates: {gateState} | hyenas: {hyenaState}");
    }

    private static void KillEnemy(string name)
    {
        GameObject enemy = FindObject(name);
        Assert.IsNotNull(enemy, name + " существует");
        if (!enemy.activeSelf)
            enemy.SetActive(true);

        Component health = enemy.GetComponent(TypeOf("Health"));
        Assert.IsNotNull(health, name + ": Health найден");
        health.GetType().GetMethod("Kill")?.Invoke(health, null);
    }

    /// <summary>Поиск по имени среди активных и неактивных объектов (GameObject.Find видит только активные).</summary>
    private static GameObject FindObject(string name)
    {
        return UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(go => go.name == name);
    }

    private sealed class HealthFacts
    {
        public Component Component;
        public bool Alive;
        public float FeetY;
    }

    private static HealthFacts HealthOf(Component player)
    {
        Component health = player.GetComponent(TypeOf("Health"));
        Collider2D collider = player.GetComponent<Collider2D>();
        return new HealthFacts
        {
            Component = health,
            Alive = health != null && (bool)Prop(health, "IsAlive"),
            FeetY = collider != null ? collider.bounds.min.y : player.transform.position.y
        };
    }

    private static Type TypeOf(string name)
    {
        return AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType(name, false))
            .FirstOrDefault(type => type != null);
    }

    private static object Prop(object target, string name)
    {
        return target?.GetType().GetProperty(name)?.GetValue(target);
    }

    private static Component[] FindComponents(string typeName, FindObjectsInactive inactive = FindObjectsInactive.Exclude)
    {
        Type type = TypeOf(typeName);
        if (type == null)
            return Array.Empty<Component>();

        return UnityEngine.Object.FindObjectsByType(type, inactive, FindObjectsSortMode.None)
            .OfType<Component>()
            .ToArray();
    }
}
