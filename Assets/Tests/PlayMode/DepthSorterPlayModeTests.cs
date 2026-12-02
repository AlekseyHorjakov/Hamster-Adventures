using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// T-0045: сортировка персонажей по глубине (GD-016).
/// Формула: sortingOrder = round(−Y × 100), только в режиме DepthLane.
/// Тесты работают на собранных в рантайме объектах (сцены не правятся, GD-018),
/// игровые типы берутся через reflection — как в остальных PlayMode-тестах проекта.
/// </summary>
public sealed class DepthSorterPlayModeTests
{
    private const float ProbeX = 5000f;

    private static Type TypeOf(string name)
    {
        return AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType(name, false))
            .FirstOrDefault(type => type != null);
    }

    /// <summary>Дальний персонаж рисуется позади ближнего: order = round(−Y × 100).</summary>
    [UnityTest]
    public IEnumerator DepthSorter_FartherCharacter_DrawsBehind_NearerOnTop()
    {
        CharacterRig near = CreateCharacter("NearProbe", new Vector2(ProbeX, 0.4f));
        CharacterRig far = CreateCharacter("FarProbe", new Vector2(ProbeX, 2.0f));

        yield return new WaitForSecondsRealtime(0.2f);

        Assert.IsTrue(near.Sorter != null && far.Sorter != null, "DepthSorter есть на обоих персонажах");
        Assert.IsTrue(near.DepthLaneActive && far.DepthLaneActive, "сортировка активна в DepthLane");
        Assert.IsNotNull(near.Group, "SortingGroup создан на корне персонажа");
        Assert.IsNotNull(far.Group, "SortingGroup создан на корне персонажа");
        Assert.IsTrue(near.Group.enabled && far.Group.enabled, "SortingGroup включён");

        Assert.AreEqual(Mathf.RoundToInt(-0.4f * 100f), near.AppliedOrder, 0, "order ближнего = round(−0.4×100)");
        Assert.AreEqual(Mathf.RoundToInt(-2.0f * 100f), far.AppliedOrder, 0, "order дальнего = round(−2.0×100)");
        Assert.Less(far.AppliedOrder, near.AppliedOrder, "дальний персонаж рисуется позади ближнего");
        Assert.AreEqual(far.AppliedOrder, far.GroupOrder, "SortingGroup получил тот же порядок");

        UnityEngine.Object.Destroy(near.Root);
        UnityEngine.Object.Destroy(far.Root);
    }

    /// <summary>В Platformer порядок прежний: группа выключена, order равен исходному (у босса 10).</summary>
    [UnityTest]
    public IEnumerator DepthSorter_Platformer_KeepsPrefabSortingOrder()
    {
        CharacterRig rig = CreateCharacter("PlatformerSortProbe", new Vector2(ProbeX, 1.2f), enterDepthLane: false);
        Behaviour group = AddSortingGroup(rig.Root, 10);

        yield return new WaitForSecondsRealtime(0.2f);

        Assert.IsFalse(rig.DepthLaneActive, "в Platformer сортировка по глубине выключена");
        Assert.AreEqual(10, rig.AppliedOrder, "порядок остался прежним (10)");
        Assert.IsFalse(group.enabled, "SortingGroup выключен — рендереры сортируются как раньше");
        Assert.AreEqual(10, (int)group.GetType().GetProperty("sortingOrder").GetValue(group), "order группы не тронут");
        Assert.AreEqual(10, rig.GroupOrder, "AppliedSortingOrder = исходный порядок группы");

        UnityEngine.Object.Destroy(rig.Root);
    }

    /// <summary>Префабы персонажей действительно содержат DepthSorter (проверка GUID из .meta).</summary>
    [Test]
    public void Prefabs_OfAllCharacters_HaveDepthSorterComponent()
    {
        string metaPath = Path.Combine(Application.dataPath, "Scripts/Rendering/DepthSorter.cs.meta");
        Assert.IsTrue(File.Exists(metaPath), "метаданные DepthSorter найдены: " + metaPath);

        Match guidMatch = Regex.Match(File.ReadAllText(metaPath), @"guid: ([0-9a-f]{32})");
        Assert.IsTrue(guidMatch.Success, "GUID скрипта DepthSorter прочитан");
        string guid = guidMatch.Groups[1].Value;

        foreach (string prefabName in new[] { "Hamster", "HamsterGirl", "Hyena", "HyenaBoss" })
        {
            string prefabPath = Path.Combine(Application.dataPath, "Prefabs", prefabName + ".prefab");
            Assert.IsTrue(File.Exists(prefabPath), "префаб найден: " + prefabPath);

            string text = File.ReadAllText(prefabPath);
            StringAssert.Contains("m_EditorClassIdentifier: Assembly-CSharp::DepthSorter", text,
                prefabName + ": компонент DepthSorter есть в префабе");
            StringAssert.Contains(guid, text,
                prefabName + ": компонент ссылается на скрипт DepthSorter по GUID");
        }
    }

    // ---------------------------------------------------------------- helpers

    private sealed class CharacterRig
    {
        public GameObject Root;
        public Component Movement;
        public Component Sorter;

        public int AppliedOrder => (int)Sorter.GetType().GetProperty("AppliedSortingOrder").GetValue(Sorter);

        public bool DepthLaneActive => (bool)Sorter.GetType().GetProperty("DepthLaneActive").GetValue(Sorter);

        public Behaviour Group => (Behaviour)Sorter.GetType().GetProperty("Group").GetValue(Sorter);

        public int GroupOrder => (int)Group.GetType().GetProperty("sortingOrder").GetValue(Group);
    }

    private static CharacterRig CreateCharacter(string name, Vector2 position, bool enterDepthLane = true)
    {
        Type movementType = TypeOf("HamsterMovement");
        Type sorterType = TypeOf("DepthSorter");
        Type modeType = TypeOf("MovementMode");
        Assert.IsNotNull(movementType, "тип HamsterMovement найден");
        Assert.IsNotNull(sorterType, "тип DepthSorter найден");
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
        Component sorter = root.AddComponent(sorterType);

        root.SetActive(true);

        if (enterDepthLane)
        {
            object depthLane = Enum.Parse(modeType, "DepthLane");
            movementType.GetMethod("SetMovementMode").Invoke(movement, new[] { depthLane });
            movementType.GetMethod("ConfigureDepthLane").Invoke(movement, new object[] { 0f, 2.7f });
            root.GetComponent<Rigidbody2D>().position = position;
        }

        return new CharacterRig
        {
            Root = root,
            Movement = movement,
            Sorter = sorter
        };
    }

    private static Behaviour AddSortingGroup(GameObject root, int order)
    {
        Type groupType = TypeOf("UnityEngine.Rendering.SortingGroup");
        Assert.IsNotNull(groupType, "тип SortingGroup доступен");

        Behaviour group = (Behaviour)root.AddComponent(groupType);
        groupType.GetProperty("sortingOrder").SetValue(group, order);
        return group;
    }
}
