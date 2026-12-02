using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// T-0050: волны в EncounterController. Следующая волна включается после зачистки
/// предыдущей, ворота открываются только после последней; старое поведение
/// (один список врагов) сохранено.
/// Сцены не правятся (GD-018) — встреча собирается в рантайме.
/// </summary>
public sealed class EncounterWavesPlayModeTests
{
    private const float EncounterX = 5000f;

    private static Type TypeOf(string name)
    {
        return AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType(name, false))
            .FirstOrDefault(type => type != null);
    }

    /// <summary>Две волны: вторая стартует после зачистки первой, ворота держатся до конца.</summary>
    [UnityTest]
    public IEnumerator Waves_StartNextAfterClear_GatesOpenOnlyAfterLastWave()
    {
        GameObject waveOneEnemyA = CreateEnemy("Wave1_A");
        GameObject waveOneEnemyB = CreateEnemy("Wave1_B");
        GameObject waveTwoEnemy = CreateEnemy("Wave2_A");
        GameObject gate = CreateGate();

        Encounter encounter = CreateEncounter(
            new[] { gate },
            new[] { waveOneEnemyA, waveOneEnemyB },
            new[] { new[] { waveOneEnemyA, waveOneEnemyB }, new[] { waveTwoEnemy } });

        Assert.AreEqual(2, encounter.WaveCount, "в бою две волны");
        Assert.IsTrue(encounter.UsesWaves, "волны включены");

        // Start компонента закрывает ворота — даём ему отработать, как в реальной сцене.
        yield return null;

        encounter.Begin();
        yield return null;

        Assert.AreEqual(0, encounter.CurrentWave, "стартовала первая волна");
        Assert.IsTrue(waveOneEnemyA.activeSelf && waveOneEnemyB.activeSelf, "первая волна активна");
        Assert.IsFalse(waveTwoEnemy.activeSelf, "вторая волна ждёт");
        Assert.IsTrue(gate.activeSelf, "ворота закрыты на время боя");

        // Зачищаем первую волну.
        Kill(waveOneEnemyA);
        Kill(waveOneEnemyB);
        yield return new WaitForSecondsRealtime(1.1f);

        Assert.AreEqual(1, encounter.CurrentWave, "после зачистки стартовала вторая волна");
        Assert.IsTrue(waveTwoEnemy.activeSelf, "вторая волна активна");
        Assert.IsTrue(gate.activeSelf, "ворота ещё закрыты — бой не окончен");
        Assert.IsFalse(encounter.IsCleared, "встреча не засчитана до последней волны");

        Kill(waveTwoEnemy);
        yield return new WaitForSecondsRealtime(0.3f);

        Assert.IsTrue(encounter.IsCleared, "после последней волны встреча засчитана");
        Assert.IsFalse(gate.activeSelf, "ворота открыты после последней волны");

        UnityEngine.Object.Destroy(waveOneEnemyA);
        UnityEngine.Object.Destroy(waveOneEnemyB);
        UnityEngine.Object.Destroy(waveTwoEnemy);
        UnityEngine.Object.Destroy(gate);
        UnityEngine.Object.Destroy(encounter.Root);
    }

    /// <summary>Обратная совместимость: без волн работает прежний один список врагов.</summary>
    [UnityTest]
    public IEnumerator LegacyEncounter_WithoutWaves_WorksAsBefore()
    {
        GameObject enemyA = CreateEnemy("Legacy_A");
        GameObject enemyB = CreateEnemy("Legacy_B");
        GameObject gate = CreateGate();

        Encounter encounter = CreateEncounter(
            new[] { gate },
            new[] { enemyA, enemyB },
            null);

        Assert.IsFalse(encounter.UsesWaves, "волны не настроены");
        Assert.AreEqual(1, encounter.WaveCount, "одна волна — прежний режим");

        // Start компонента закрывает ворота — даём ему отработать, как в реальной сцене.
        yield return null;

        encounter.Begin();
        yield return null;

        Assert.IsTrue(enemyA.activeSelf && enemyB.activeSelf, "оба врага активны сразу");
        Assert.IsTrue(gate.activeSelf, "ворота закрыты");

        Kill(enemyA);
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.IsFalse(encounter.IsCleared, "один враг ещё жив — бой идёт");

        Kill(enemyB);
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.IsTrue(encounter.IsCleared, "зачистка засчитана");
        Assert.IsFalse(gate.activeSelf, "ворота открыты");

        UnityEngine.Object.Destroy(enemyA);
        UnityEngine.Object.Destroy(enemyB);
        UnityEngine.Object.Destroy(gate);
        UnityEngine.Object.Destroy(encounter.Root);
    }

    // ---------------------------------------------------------------- helpers

    private sealed class Encounter
    {
        public GameObject Root;
        public Component Controller;

        public int WaveCount => (int)Controller.GetType().GetProperty("WaveCount").GetValue(Controller);
        public int CurrentWave => (int)Controller.GetType().GetProperty("CurrentWave").GetValue(Controller);
        public bool IsCleared => (bool)Controller.GetType().GetProperty("IsCleared").GetValue(Controller);
        public bool UsesWaves => (bool)Controller.GetType().GetProperty("UsesWaves").GetValue(Controller);

        public void Begin()
        {
            Controller.GetType().GetMethod("BeginEncounter").Invoke(Controller, null);
        }
    }


    private static Encounter CreateEncounter(
        GameObject[] gates,
        GameObject[] legacyEnemies,
        GameObject[][] waveEnemies)
    {
        Type encounterType = TypeOf("EncounterController");
        Assert.IsNotNull(encounterType, "тип EncounterController найден");

        var root = new GameObject("EncounterProbe");
        root.transform.position = new Vector3(EncounterX, 1f, 0f);
        Component controller = root.AddComponent(encounterType);

        // LevelFlowController не нужен: сообщения и комнаты в тесте не проверяются.
        SetField(controller, "enemies", legacyEnemies);
        SetField(controller, "gates", gates);
        SetField(controller, "activateByBounds", false);
        SetField(controller, "waveDelay", 1f);

        if (waveEnemies != null)
        {
            Type waveType = TypeOf("EncounterWave");
            Assert.IsNotNull(waveType, "тип EncounterWave найден");

            Array waves = Array.CreateInstance(waveType, waveEnemies.Length);
            for (int i = 0; i < waveEnemies.Length; i++)
            {
                object wave = Activator.CreateInstance(waveType);
                waveType.GetField("enemies").SetValue(wave, waveEnemies[i]);
                waveType.GetField("label").SetValue(wave, "Волна " + (i + 1));
                waves.SetValue(wave, i);
            }

            SetField(controller, "useWaves", true);
            SetField(controller, "waves", waves);
        }

        return new Encounter { Root = root, Controller = controller };
    }

    private static void SetField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(field, "поле " + fieldName + " найдено у " + target.GetType().Name);
        field.SetValue(target, value);
    }

    private static GameObject CreateEnemy(string name)
    {
        Type healthType = TypeOf("Health");
        Assert.IsNotNull(healthType, "тип Health найден");

        var enemy = new GameObject(name);
        enemy.transform.position = new Vector3(EncounterX, 1f, 0f);
        enemy.AddComponent(healthType);
        enemy.SetActive(false);
        return enemy;
    }

    private static void Kill(GameObject enemy)
    {
        enemy.SetActive(true);
        Component health = enemy.GetComponent(TypeOf("Health"));
        Assert.IsNotNull(health, "у противника есть Health");
        health.GetType().GetMethod("Kill").Invoke(health, null);
    }

    private static GameObject CreateGate()
    {
        var gate = new GameObject("GateProbe");
        gate.SetActive(false);
        return gate;
    }
}
