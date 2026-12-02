using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Смоук-тест босса комнаты 17: HP 140, фазы 2 и 3 по порогам (0.66 / 0.33),
/// смена состояния аниматора на Boss_P2_* / Boss_P3_*, смерть проигрывает Boss_Death,
/// босс не «залипает» в Attack.
/// Как и остальные Play Mode тесты проекта, обращается к игровым типам через reflection:
/// у сборки тестов нет ссылки на Assembly-CSharp.
/// </summary>
public sealed class BossSmokePlayModeTests
{
    /// <summary>Имена боссовых состояний без фазы: Animator.Play(StateName(kind)).</summary>
    private static readonly string[] PhaseStateKinds =
    {
        "Idle", "Run", "Attack", "Hit", "Jump", "SuperAttack"
    };

    private static Type TypeOf(string name)
    {
        return AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType(name, false))
            .FirstOrDefault(type => type != null);
    }

    [UnityTest]
    public IEnumerator Boss_Arena17_PhasesAnimatorAndDeath()
    {
        Time.timeScale = 1f;

        Type bossType = TypeOf("HyenaBossController");
        Type healthType = TypeOf("Health");
        Type damageInfoType = TypeOf("DamageInfo");
        Type gameSessionType = TypeOf("GameSession");
        Type gameProgressType = TypeOf("GameProgress");
        Type gameModeType = TypeOf("GameMode");

        Assert.IsNotNull(bossType, "тип HyenaBossController найден");
        Assert.IsNotNull(healthType, "тип Health найден");
        Assert.IsNotNull(damageInfoType, "тип DamageInfo найден");
        Assert.IsNotNull(gameSessionType, "тип GameSession найден");
        Assert.IsNotNull(gameProgressType, "тип GameProgress найден");
        Assert.IsNotNull(gameModeType, "тип GameMode найден");

        object coop = Enum.Parse(gameModeType, "Coop");
        gameSessionType.GetMethod("SetMode", BindingFlags.Public | BindingFlags.Static)
            .Invoke(null, new[] { coop });
        gameProgressType.GetMethod("StartNew", BindingFlags.Public | BindingFlags.Static)
            .Invoke(null, new[] { coop });

        AsyncOperation load = SceneManager.LoadSceneAsync("Level01_Full");

        while (load != null && !load.isDone)
            yield return null;

        yield return null;
        yield return new WaitForSecondsRealtime(0.6f);

        Component boss = FindArenaBoss(bossType);
        Assert.IsNotNull(boss, "босс на арене комнаты 17 (x 610..696) не найден среди активных");
        Assert.IsTrue(boss.gameObject.activeInHierarchy, "босс комнаты 17 активен в сцене");

        Component health = boss.GetComponent(healthType);
        Assert.IsNotNull(health, "у босса есть компонент Health");

        PropertyInfo maxProperty = healthType.GetProperty("Max");
        PropertyInfo currentProperty = healthType.GetProperty("Current");
        PropertyInfo aliveProperty = healthType.GetProperty("IsAlive");
        PropertyInfo phaseProperty = bossType.GetProperty("Phase");
        PropertyInfo stateProperty = bossType.GetProperty("State");
        Assert.IsNotNull(maxProperty, "Health.Max");
        Assert.IsNotNull(currentProperty, "Health.Current");
        Assert.IsNotNull(aliveProperty, "Health.IsAlive");
        Assert.IsNotNull(phaseProperty, "HyenaBossController.Phase");
        Assert.IsNotNull(stateProperty, "HyenaBossController.State");

        Animator animator = boss.GetComponentInChildren<Animator>(true);
        Assert.IsNotNull(animator, "у босса есть Animator");
        Assert.IsNotNull(animator.runtimeAnimatorController, "у Animator босса есть контроллер");

        float max = (float)maxProperty.GetValue(health);
        float current = (float)currentProperty.GetValue(health);

        Debug.Log($"[BossTest] объект={boss.name} pos={boss.transform.position} " +
                  $"max={max:0.#} current={current:0.#} phase={phaseProperty.GetValue(boss)} " +
                  $"state={stateProperty.GetValue(boss)} animator={animator.runtimeAnimatorController.name}");

        Assert.AreEqual(140f, max, 0.01f, "по спецификации у босса 140 HP");
        Assert.AreEqual(max, current, 0.01f, "босс начинает бой с полным HP");
        Assert.AreEqual(1, (int)phaseProperty.GetValue(boss), "босс начинает в фазе 1");
        Assert.AreNotEqual("Attack", stateProperty.GetValue(boss).ToString(),
            "до сближения с героями босс не сидит в Attack");

        // --- Фаза 1 → 2: порог 0.66 * 140 = 92.4 -------------------------------------
        DealDamage(healthType, damageInfoType, health, 50f);
        yield return null;
        yield return new WaitForSecondsRealtime(0.25f);

        float afterFirst = (float)currentProperty.GetValue(health);
        int phaseAfterFirst = (int)phaseProperty.GetValue(boss);
        string stateAfterFirst = stateProperty.GetValue(boss).ToString();

        Debug.Log($"[BossTest] после 50 урона: hp={afterFirst:0.#} phase={phaseAfterFirst} " +
                  $"state={stateAfterFirst} animator={AnimatorStateNames(animator)}");

        Assert.Less(afterFirst, max * 0.66f, "HP ниже порога фазы 2 (92.4)");
        Assert.AreEqual(2, phaseAfterFirst, "босс перешёл в фазу 2 по порогу HP");
        Assert.IsTrue(AnimatorPlaysPhase(animator, 2),
            "аниматор босса проигрывает Boss_P2_*, а не остался на клипах фазы 1: " +
            AnimatorStateNames(animator));
        Assert.AreNotEqual("Attack", stateAfterFirst,
            "после смены фазы босс не застревает в Attack");

        // Неуязвимость перехода фазы — 1.0 с, ждём с запасом.
        yield return new WaitForSecondsRealtime(1.15f);

        // --- Фаза 2 → 3: порог 0.33 * 140 = 46.2 -------------------------------------
        DealDamage(healthType, damageInfoType, health, 50f);
        yield return null;
        yield return new WaitForSecondsRealtime(0.25f);

        float afterSecond = (float)currentProperty.GetValue(health);
        int phaseAfterSecond = (int)phaseProperty.GetValue(boss);

        Debug.Log($"[BossTest] после второго урона: hp={afterSecond:0.#} phase={phaseAfterSecond} " +
                  $"state={stateProperty.GetValue(boss)} animator={AnimatorStateNames(animator)}");

        Assert.Greater(afterSecond, 0f, "босс ещё жив после двух попаданий");
        Assert.Less(afterSecond, max * 0.33f, "HP ниже порога фазы 3 (46.2)");
        Assert.AreEqual(3, phaseAfterSecond, "босс перешёл в фазу 3 по порогу HP");
        Assert.IsTrue(AnimatorPlaysPhase(animator, 3),
            "аниматор босса проигрывает Boss_P3_*: " + AnimatorStateNames(animator));

        yield return new WaitForSecondsRealtime(1.15f);

        // --- Смерть: HP ≤ 0 → Boss_Death ---------------------------------------------
        DealDamage(healthType, damageInfoType, health, 60f);
        yield return null;
        yield return new WaitForSecondsRealtime(0.3f);

        float afterDeath = (float)currentProperty.GetValue(health);
        string stateAfterDeath = stateProperty.GetValue(boss).ToString();

        Debug.Log($"[BossTest] после добивания: hp={afterDeath:0.#} state={stateAfterDeath} " +
                  $"alive={aliveProperty.GetValue(health)} animator={AnimatorStateNames(animator)}");

        Assert.AreEqual(0f, afterDeath, 0.01f, "HP босса обнуляется");
        Assert.IsFalse((bool)aliveProperty.GetValue(health), "босс мёртв");
        Assert.AreEqual("Dead", stateAfterDeath, "автомат босса перешёл в Dead");
        Assert.IsTrue(AnimatorPlays(animator, "Boss_Death"),
            "при HP ≤ 0 проигрывается Boss_Death: " + AnimatorStateNames(animator));

        // «Не залипает»: добивание мёртвого босса ничего не меняет и не роняет состояние.
        DealDamage(healthType, damageInfoType, health, 40f);
        yield return null;
        Assert.AreEqual(0f, (float)currentProperty.GetValue(health), 0.01f,
            "урон по мёртвому боссу не меняет HP");
        Assert.AreEqual("Dead", stateProperty.GetValue(boss).ToString(),
            "мёртвый босс остаётся в Dead, а не возвращается в Attack/Chase");

        Time.timeScale = 1f;
    }

    /// <summary>
    /// T-0044: после смерти босса ворота арены должны открыться, а коридор комнаты 17 → 18
    /// (x 600..748 на высоте героя) стать проходимым. Проверяются две вещи:
    /// 1) состояние массива gates у Encounter_Босс (единственный код, который умеет их открывать —
    ///    EncounterController.ClearEncounter → SetGates(false));
    /// 2) отсутствие сплошных коллайдеров в полосе прохода.
    /// </summary>
    [UnityTest]
    public IEnumerator Boss_ArenaGates_OpenAfterBossDeath_AndFinishReachable()
    {
        Time.timeScale = 1f;

        Type bossType = TypeOf("HyenaBossController");
        Type healthType = TypeOf("Health");
        Type damageInfoType = TypeOf("DamageInfo");
        Type encounterType = TypeOf("EncounterController");
        Type gameSessionType = TypeOf("GameSession");
        Type gameProgressType = TypeOf("GameProgress");
        Type gameModeType = TypeOf("GameMode");

        Assert.IsNotNull(encounterType, "тип EncounterController найден");

        object coop = Enum.Parse(gameModeType, "Coop");
        gameSessionType.GetMethod("SetMode", BindingFlags.Public | BindingFlags.Static).Invoke(null, new[] { coop });
        gameProgressType.GetMethod("StartNew", BindingFlags.Public | BindingFlags.Static).Invoke(null, new[] { coop });

        AsyncOperation load = SceneManager.LoadSceneAsync("Level01_Full");

        while (load != null && !load.isDone)
            yield return null;

        yield return null;
        yield return new WaitForSecondsRealtime(0.6f);

        GameObject encounterObject = GameObject.Find("Encounter_Босс");
        Assert.IsNotNull(encounterObject, "Encounter_Босс найден по имени");
        Component encounter = encounterObject.GetComponent(encounterType);
        Assert.IsNotNull(encounter, "у Encounter_Босс есть EncounterController");

        GameObject[] gates = GetPrivateArray<GameObject>(encounter, "gates");
        Assert.IsTrue(gates.Length > 0,
            "в Encounter_Босс подключены ворота арены (поле gates) — иначе их нечем открыть: " +
            "EncounterController.ClearEncounter вызывает SetGates(false) только для ссылок инспектора");

        string GateStates() => string.Join("; ", gates.Select(g =>
            g == null ? "<null>" : $"{g.name}@{g.transform.position.x:0.0} active={g.activeInHierarchy}"));

        // Бой начинается по входу героя в коробку энкаунтера (x 612..616): ворота должны закрыться.
        GameObject hero = GameObject.Find("Hamster");
        Assert.IsNotNull(hero, "герой Hamster найден");
        Rigidbody2D heroBody = hero.GetComponent<Rigidbody2D>();
        Assert.IsNotNull(heroBody, "у героя есть Rigidbody2D");

        Vector2 arenaEntrance = new Vector2(613.5f, 1.6f);
        heroBody.simulated = true;
        heroBody.position = arenaEntrance;
        heroBody.linearVelocity = Vector2.zero;
        hero.transform.position = arenaEntrance;
        Physics2D.SyncTransforms();

        yield return new WaitForFixedUpdate();
        yield return new WaitForSecondsRealtime(0.5f);

        Debug.Log($"[BossGate] после входа героя в арену: {GateStates()}");

        Assert.IsTrue(gates.Any(gate => gate != null && gate.activeInHierarchy),
            "на время боя ворота арены закрыты (активны): " + GateStates());

        Component boss = FindArenaBoss(bossType);
        Assert.IsNotNull(boss, "босс арены найден");

        Component health = boss.GetComponent(healthType);
        Assert.IsNotNull(health, "у босса есть Health");

        // Убиваем босса так же, как в смоук-тесте: 50 → 50 → 60 с паузами на неуязвимость фазы.
        DealDamage(healthType, damageInfoType, health, 50f);
        yield return new WaitForSecondsRealtime(1.15f);
        DealDamage(healthType, damageInfoType, health, 50f);
        yield return new WaitForSecondsRealtime(1.15f);
        DealDamage(healthType, damageInfoType, health, 60f);
        yield return null;
        yield return new WaitForSecondsRealtime(0.6f);

        Assert.IsFalse((bool)healthType.GetProperty("IsAlive").GetValue(health), "босс мёртв перед проверкой ворот");

        bool cleared = (bool)encounterType.GetProperty("IsCleared").GetValue(encounter);

        Debug.Log($"[BossGate] после смерти босса: cleared={cleared} gates={gates.Length}: {GateStates()}");

        Assert.IsTrue(cleared, "энкаунтер босса засчитан как зачищенный после смерти босса");
        Assert.IsTrue(gates.All(gate => gate == null || !gate.activeInHierarchy),
            "после смерти босса ворота арены открыты (выключены): " + GateStates());

        // Полоса прохода до финиша. Правая граница уровня — глухая стена ZoneOneEndBoundary на x=748
        // (конец уровня по спецификации), она не дефект, поэтому в проверку прохода не входит
        // и печатается отдельно как факт.
        Collider2D[] corridorEdge = SolidCollidersInCorridor(744f, 750f, healthType);
        Collider2D[] blocked = SolidCollidersInCorridor(600f, 744f, healthType);
        string blockers = string.Join("; ", blocked.Select(c =>
            $"{c.name}@({c.bounds.center.x:0.0},{c.bounds.center.y:0.0}) size=({c.bounds.size.x:0.0}x{c.bounds.size.y:0.0})"));
        string edge = string.Join("; ", corridorEdge.Select(c => $"{c.name}@{c.bounds.center.x:0.0}"));

        Debug.Log($"[BossGate] сплошных коллайдеров в полосе 600..744: {blocked.Length}. {blockers}");
        Debug.Log($"[BossGate] граница уровня 744..750 (ожидается стена конца уровня): {edge}");

        Assert.IsEmpty(blocked,
            "коридор от арены (600) до финиша (744) проходим на высоте героя, блокируют: " + blockers);

        Time.timeScale = 1f;
    }

    /// <summary>
    /// Сплошные (не триггеры) включённые коллайдеры в полосе прохода по высоте героя.
    /// Пол и герои/враги (у них есть Health) в выборку не попадают.
    /// </summary>
    private static Collider2D[] SolidCollidersInCorridor(float minX, float maxX, Type healthType)
    {
        Vector2 center = new Vector2((minX + maxX) * 0.5f, 2.6f);
        Vector2 size = new Vector2(maxX - minX, 1.6f);
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f);

        return hits
            .Where(hit => hit != null && !hit.isTrigger && hit.enabled && hit.gameObject.activeInHierarchy)
            .Where(hit => hit.GetComponentInParent(healthType) == null)
            .ToArray();
    }

    private static T[] GetPrivateArray<T>(object target, string fieldName) where T : UnityEngine.Object
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        return field != null ? field.GetValue(target) as T[] ?? Array.Empty<T>() : Array.Empty<T>();
    }

    /// <summary>Наносит урон боссу через Health.TakeDamage(DamageInfo) — публичный API.</summary>
    private static void DealDamage(Type healthType, Type damageInfoType, Component health, float amount)
    {
        object info = Activator.CreateInstance(damageInfoType);
        damageInfoType.GetField("amount").SetValue(info, amount);
        damageInfoType.GetField("hitPoint").SetValue(info, (Vector2)health.transform.position + Vector2.up);

        MethodInfo takeDamage = healthType.GetMethod("TakeDamage", BindingFlags.Public | BindingFlags.Instance);
        Assert.IsNotNull(takeDamage, "у Health есть публичный TakeDamage(DamageInfo)");
        takeDamage.Invoke(health, new[] { info });
    }

    /// <summary>Ищет активного босса на арене комнаты 17 (Room_17: x 610..696).</summary>
    private static Component FindArenaBoss(Type bossType)
    {
        UnityEngine.Object[] found = UnityEngine.Object.FindObjectsByType(
            bossType, FindObjectsInactive.Include, FindObjectsSortMode.None);

        Component best = null;

        foreach (Component candidate in found.OfType<Component>())
        {
            float x = candidate.transform.position.x;
            bool inArena = x >= 610f && x <= 696f;

            Debug.Log($"[BossTest] кандидат {candidate.name} pos={candidate.transform.position} " +
                      $"activeInHierarchy={candidate.gameObject.activeInHierarchy} вАрене={inArena}");

            if (!inArena || !candidate.gameObject.activeInHierarchy || best != null)
                continue;

            best = candidate;
        }

        return best;
    }

    private static bool AnimatorPlays(Animator animator, string stateName)
    {
        return animator.GetCurrentAnimatorStateInfo(0).IsName(stateName)
               || animator.GetNextAnimatorStateInfo(0).IsName(stateName);
    }

    private static bool AnimatorPlaysPhase(Animator animator, int phase)
    {
        string prefix = "Boss_P" + phase + "_";

        foreach (string kind in PhaseStateKinds)
        {
            if (AnimatorPlays(animator, prefix + kind))
                return true;
        }

        return false;
    }

    private static string AnimatorStateNames(Animator animator)
    {
        string current = "?";
        string prefix = "Boss_P";

        foreach (int phase in new[] { 1, 2, 3 })
        {
            foreach (string kind in PhaseStateKinds)
            {
                string name = prefix + phase + "_" + kind;
                if (animator.GetCurrentAnimatorStateInfo(0).IsName(name))
                    current = name;
            }
        }

        if (animator.GetCurrentAnimatorStateInfo(0).IsName("Boss_Death"))
            current = "Boss_Death";

        string next = animator.IsInTransition(0) ? " переход" : string.Empty;
        return current + next;
    }
}
