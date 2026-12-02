using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// T-0046: боевая линия арены (GD-016). Попадание проходит, только если |Δy| цели
/// и атакующего не больше <c>HitData.depthTolerance</c> (по умолчанию 0.55).
/// В платформенном режиме фильтр выключен и урон прежний.
/// </summary>
public sealed class BattleLinePlayModeTests
{
    private const float ProbeX = 5000f;
    private const float TargetDamage = 10f;

    private static Type TypeOf(string name)
    {
        return AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType(name, false))
            .FirstOrDefault(type => type != null);
    }

    /// <summary>Допуск боевой линии по умолчанию — 0.55 юнита (GD-016).</summary>
    [Test]
    public void HitData_DefaultDepthTolerance_Is_055()
    {
        object data = CreateHitData();
        float tolerance = (float)data.GetType().GetField("depthTolerance").GetValue(data);
        Assert.AreEqual(0.55f, tolerance, 0.0001f, "HitData.depthTolerance по умолчанию 0.55");
    }

    /// <summary>Платформенный режим: фильтра нет, бьются все цели внутри коробки.</summary>
    [UnityTest]
    public IEnumerator Platformer_Hitbox_DamagesEveryTargetInBox()
    {
        CombatRig rig = CreateCombatRig(filterEnabled: false);

        yield return HitAndSettle(rig);

        Assert.IsFalse(rig.HitboxFilterActive, "в Platformer фильтр по боевой линии выключен");
        Assert.AreEqual(TargetDamage, rig.FarDamage, 0.001f,
            "дальняя по Y цель вне боевой линии всё равно получает урон, как раньше");
        foreach (TargetProbe target in rig.Targets)
            Assert.AreEqual(TargetDamage, target.Damage, 0.001f,
                "цель " + target.Label + " получила урон в Platformer");

        DestroyRig(rig);
    }

    /// <summary>DepthLane: попадают только цели на линии, остальные — промах без урона.</summary>
    [UnityTest]
    public IEnumerator DepthLane_Hitbox_DamagesOnlyTargetsOnBattleLine()
    {
        CombatRig rig = CreateCombatRig(filterEnabled: true);

        yield return HitAndSettle(rig);

        Assert.IsTrue(rig.HitboxFilterActive, "фильтр по боевой линии включён");

        TargetProbe onLine = Find(rig, 0f);
        TargetProbe nearLine = Find(rig, 0.3f);
        TargetProbe offLine = Find(rig, 0.9f);

        Assert.AreEqual(TargetDamage, onLine.Damage, 0.001f, "цель на линии (Δy=0) получила урон");
        Assert.AreEqual(TargetDamage, nearLine.Damage, 0.001f, "цель в допуске (Δy=0.3) получила урон");
        Assert.AreEqual(0f, offLine.Damage, 0.001f,
            "цель вне боевой линии (Δy=0.9 > 0.55) не получила урон — промах");

        DestroyRig(rig);
    }

    /// <summary>Герой с HamsterMovement в DepthLane включает фильтр сам, без ручного флага.</summary>
    [UnityTest]
    public IEnumerator DepthLane_HeroOwnedHitbox_EnablesFilterAutomatically()
    {
        CombatRig rig = CreateCombatRig(filterEnabled: false);
        AttachDepthLaneHero(rig);

        yield return null;

        Assert.IsTrue(rig.HitboxFilterActive, "у героя в DepthLane боевая линия включается автоматически");
        Assert.AreEqual(0.55f, rig.HitboxTolerance, 0.0001f, "допуск берётся из HitData");

        DestroyRig(rig);
    }

    // ---------------------------------------------------------------- helpers

    private sealed class TargetProbe
    {
        public GameObject Root;
        public Component Health;
        public string Label;

        public float Damage
        {
            get
            {
                float current = (float)Health.GetType().GetProperty("Current").GetValue(Health);
                return 100f - current;
            }
        }
    }

    private sealed class CombatRig
    {
        public GameObject Root;
        public GameObject HitboxObject;
        public Component Hitbox;
        public object HitData;
        public List<TargetProbe> Targets = new List<TargetProbe>();

        public bool HitboxFilterActive =>
            (bool)Hitbox.GetType().GetProperty("DepthFilterActive").GetValue(Hitbox);

        public float HitboxTolerance =>
            (float)Hitbox.GetType().GetProperty("DepthTolerance").GetValue(Hitbox);

        public float FarDamage
        {
            get
            {
                TargetProbe far = Find(this, 0.9f);
                return far != null ? far.Damage : 0f;
            }
        }
    }

    private static TargetProbe Find(CombatRig rig, float offsetY)
    {
        return rig.Targets.FirstOrDefault(target => Mathf.Abs(target.Root.transform.position.y - (ProbeY + offsetY)) < 0.01f);
    }

    private const float ProbeY = 1f;

    private static object CreateHitData()
    {
        Type hitDataType = TypeOf("HitData");
        Assert.IsNotNull(hitDataType, "тип HitData найден");

        object data = ScriptableObject.CreateInstance(hitDataType);
        SetField(data, "damage", TargetDamage);
        SetField(data, "knockback", 0f);
        SetField(data, "hitStop", 0f);
        SetField(data, "hitStun", 0f);
        SetField(data, "launchVelocity", Vector2.zero);
        SetField(data, "reactionTilt", 0f);
        SetField(data, "cameraShakeStrength", 0f);
        SetField(data, "cameraShakeDuration", 0f);
        SetField(data, "sparkCount", 1);
        SetField(data, "hitboxSize", new Vector2(2f, 2f));
        SetField(data, "hitboxOffset", new Vector2(0.9f, 0f));
        return data;
    }

    private static void SetField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName);
        Assert.IsNotNull(field, "поле " + fieldName + " найдено у " + target.GetType().Name);
        field.SetValue(target, value);
    }

    private static CombatRig CreateCombatRig(bool filterEnabled)
    {
        Type healthType = TypeOf("Health");
        Type hitboxType = TypeOf("Hitbox");
        Assert.IsNotNull(healthType, "тип Health найден");
        Assert.IsNotNull(hitboxType, "тип Hitbox найден");

        var rig = new CombatRig { HitData = CreateHitData() };

        var root = new GameObject("BattleLineAttacker");
        root.transform.position = new Vector3(ProbeX, ProbeY, 0f);
        root.AddComponent<BoxCollider2D>();
        rig.Root = root;
        root.AddComponent(healthType);

        var hitboxObject = new GameObject("Hitbox");
        hitboxObject.transform.SetParent(root.transform, false);
        rig.HitboxObject = hitboxObject;
        rig.Hitbox = hitboxObject.AddComponent(hitboxType);
        hitboxObject.SetActive(true);

        if (filterEnabled)
            hitboxType.GetMethod("SetDepthFilterEnabled").Invoke(rig.Hitbox, new object[] { true });

        foreach (float offsetY in new[] { 0f, 0.3f, 0.9f })
        {
            var target = new GameObject("Target_" + offsetY.ToString("0.0"));
            target.transform.position = new Vector3(ProbeX + 1f, ProbeY + offsetY, 0f);
            target.AddComponent<BoxCollider2D>();
            Component health = target.AddComponent(healthType);

            rig.Targets.Add(new TargetProbe
            {
                Root = target,
                Health = health,
                Label = "Δy=" + offsetY.ToString("0.0")
            });
        }

        return rig;
    }

    private static IEnumerator HitAndSettle(CombatRig rig)
    {
        MethodInfo activate = rig.Hitbox.GetType().GetMethod("Activate");
        activate.Invoke(rig.Hitbox, new[] { rig.HitData, (object)1 });

        for (int step = 0; step < 4; step++)
            yield return new WaitForFixedUpdate();

        yield return null;
    }

    /// <summary>
    /// Убирает за собой бойцов: иначе активный Hitbox предыдущего теста
    /// продолжает бить цели следующего (они стоят в одной точке полигона).
    /// </summary>
    private static void DestroyRig(CombatRig rig)
    {
        if (rig.Hitbox != null)
            rig.Hitbox.GetType().GetMethod("Deactivate").Invoke(rig.Hitbox, null);

        foreach (TargetProbe target in rig.Targets)
        {
            if (target.Root != null)
                UnityEngine.Object.Destroy(target.Root);
        }

        if (rig.HitboxObject != null)
            UnityEngine.Object.Destroy(rig.HitboxObject);

        if (rig.Root != null)
            UnityEngine.Object.Destroy(rig.Root);
    }

    private static void AttachDepthLaneHero(CombatRig rig)
    {
        Type movementType = TypeOf("HamsterMovement");
        Type modeType = TypeOf("MovementMode");
        Assert.IsNotNull(movementType, "тип HamsterMovement найден");
        Assert.IsNotNull(modeType, "тип MovementMode найден");

        Component movement = rig.Root.AddComponent(movementType);
        object depthLane = Enum.Parse(modeType, "DepthLane");
        movementType.GetMethod("SetMovementMode").Invoke(movement, new[] { depthLane });

        // Повторная активация удара: ownerMovement перечитывается в Activate.
        MethodInfo activate = rig.Hitbox.GetType().GetMethod("Activate");
        activate.Invoke(rig.Hitbox, new[] { rig.HitData, (object)1 });
    }
}
