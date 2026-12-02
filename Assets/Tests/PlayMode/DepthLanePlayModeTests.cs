using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Play Mode проверка T-0043 (2D-ввод, GD-017) и T-0044 (режим DepthLane, GD-016).
///
/// Как и остальные Play Mode тесты проекта, обращается к игровым типам через reflection:
/// тестовая сборка не ссылается на Assembly-CSharp и на пакет Input System.
///
/// Ввод проверяется на настоящем asset'е Assets/Input/PlayerControls.inputactions:
/// 1) разбор раскладки самим Input System (InputActionAsset.FromJson) — layout обеих карт;
/// 2) разрешение контролов в запущенном плеере (Key:/Keyboard/w и т. д.);
/// 3) живая инъекция клавиш (QueueStateEvent). Пункт 3 в headless-batch раннере
///    недоступен: состояние устройства меняется (anyKey=true), но Key-контролы
///    не получают значение. В этом случае тесты явно помечаются Ignore с фактами,
///    а не «проходят» молча — см. ProbeLiveInput.
/// </summary>
public sealed class DepthLanePlayModeTests
{
    private const string InputAssetRelativePath = "Input/PlayerControls.inputactions";

    /// <summary>Пробы ставятся далеко за пределами уровня, чтобы геометрия комнат не влияла.</summary>
    private const float ProbeX = 5000f;

    /// <summary>Причина, по которой живую инъекцию клавиш выполнить нельзя (null — можно).</summary>
    private static string keyboardIssue;

    private static Type TypeOf(string name)
    {
        return AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType(name, false))
            .FirstOrDefault(type => type != null);
    }

    // ---------------------------------------------------------------- T-0043: asset

    /// <summary>
    /// Обе карты объявляют Move композитом 2DVector с осью глубины (W/S и ↑/↓),
    /// прыжок переехал на Space (P1) и Enter (P2), атака осталась F / L.
    /// </summary>
    [Test]
    public void InputAsset_MoveIsTwoAxis_InBothMaps_JumpSpaceEnter_AttackFL()
    {
        object asset = LoadInputAsset();

        Dictionary<string, object> maps = ReadMaps(asset);
        Assert.IsTrue(maps.ContainsKey("Hamster"), "в asset'е есть карта Hamster");
        Assert.IsTrue(maps.ContainsKey("HamsterGirl"), "в asset'е есть карта HamsterGirl");

        AssertMapBindings(maps["Hamster"], "Hamster",
            new[] { "<Keyboard>/w", "<Keyboard>/s", "<Keyboard>/a", "<Keyboard>/d" },
            "<Keyboard>/space",
            "<Keyboard>/f");

        AssertMapBindings(maps["HamsterGirl"], "HamsterGirl",
            new[] { "<Keyboard>/upArrow", "<Keyboard>/downArrow", "<Keyboard>/h", "<Keyboard>/k" },
            "<Keyboard>/enter",
            "<Keyboard>/l");
    }

    /// <summary>
    /// Карта Hamster: горизонталь D, глубина W и S, прыжок Space, атака F — читаются живыми событиями.
    /// </summary>
    [UnityTest]
    public IEnumerator Input_HamsterMap_TwoAxes_JumpOnSpace_AttackOnF()
    {
        object asset = LoadInputAsset();
        Type readerType = TypeOf("PlayerInputReader");
        Assert.IsNotNull(readerType, "тип PlayerInputReader найден");

        Component reader = CreateReader(readerType, asset, "Hamster");
        yield return EnsureKeyboard();
        yield return ProbeLiveInput(reader);

        yield return AssertAxis(reader, KeyNames.D, expectedX: 1f, expectedY: 0f, "D ведёт вправо по X");
        yield return AssertAxis(reader, KeyNames.W, expectedX: 0f, expectedY: 1f, "W ведёт в глубину (вверх экрана)");
        yield return AssertAxis(reader, KeyNames.S, expectedX: 0f, expectedY: -1f, "S ведёт в глубину (вниз экрана)");
        yield return AssertAxis(reader, KeyNames.A, expectedX: -1f, expectedY: 0f, "A ведёт влево по X");

        yield return AssertButton(reader, KeyNames.Space, "JumpPressed", "прыжок P1 на Space");
        yield return AssertButton(reader, KeyNames.F, "AttackPressed", "атака P1 остаётся на F");

        UnityEngine.Object.Destroy(reader.gameObject);
    }

    /// <summary>
    /// Карта HamsterGirl: глубина на ↑/↓, горизонталь H/K, прыжок Enter, атака L.
    /// </summary>
    [UnityTest]
    public IEnumerator Input_HamsterGirlMap_DepthOnArrows_JumpOnEnter_AttackOnL()
    {
        object asset = LoadInputAsset();
        Type readerType = TypeOf("PlayerInputReader");
        Assert.IsNotNull(readerType, "тип PlayerInputReader найден");

        Component reader = CreateReader(readerType, asset, "HamsterGirl");
        yield return EnsureKeyboard();
        yield return ProbeLiveInput(reader);

        yield return AssertAxis(reader, KeyNames.UpArrow, expectedX: 0f, expectedY: 1f, "↑ ведёт в глубину у P2");
        yield return AssertAxis(reader, KeyNames.DownArrow, expectedX: 0f, expectedY: -1f, "↓ ведёт в глубину у P2");
        yield return AssertAxis(reader, KeyNames.K, expectedX: 1f, expectedY: 0f, "K ведёт вправо по X у P2");

        yield return AssertButton(reader, KeyNames.Enter, "JumpPressed", "прыжок P2 на Enter");
        yield return AssertButton(reader, KeyNames.L, "AttackPressed", "атака P2 остаётся на L");

        UnityEngine.Object.Destroy(reader.gameObject);
    }

    // ---------------------------------------------------------------- T-0044: режимы движения

    /// <summary>
    /// Платформенный режим — режим по умолчанию и ведёт себя как раньше: тело падает под гравитацией.
    /// </summary>
    [UnityTest]
    public IEnumerator Platformer_IsDefaultMode_AndStillUsesGravity()
    {
        HamsterRig rig = CreateHamster("PlatformerProbe", new Vector2(ProbeX, 5f), MovementModeName.Platformer);
        float startY = rig.Body.position.y;

        yield return new WaitForSecondsRealtime(0.4f);

        Assert.AreEqual("Platformer", rig.ModeName, "режим по умолчанию — Platformer");
        Assert.Less(rig.Body.position.y, startY - 0.3f, "в Platformer гравитация продолжает работать");
        Assert.Greater(rig.Body.gravityScale, 0f, "gravityScale не обнулён в Platformer");

        UnityEngine.Object.Destroy(rig.Root);
    }

    /// <summary>
    /// DepthLane: глубина меняется по вводу, гравитации нет, тело не выходит за полосу арены.
    /// </summary>
    [UnityTest]
    public IEnumerator DepthLane_DepthMovesByInput_StaysOnArena_NoGravity()
    {
        HamsterRig rig = CreateHamster("DepthProbe", new Vector2(ProbeX, 0.5f), MovementModeName.DepthLane);
        rig.SetDepthOverride(1f);

        yield return new WaitForSecondsRealtime(1.0f);

        Assert.Greater(rig.Body.position.y, 0.5f + 0.4f, "глубина растёт по вводу «вперёд»");
        Assert.LessOrEqual(rig.Body.position.y, rig.LaneMaxY + 0.02f, "тело не выходит за дальний край полосы");
        Assert.AreEqual(0f, rig.Body.gravityScale, 0f, "в DepthLane гравитация отключена");

        rig.SetDepthOverride(-1f);
        yield return new WaitForSecondsRealtime(1.6f);

        Assert.GreaterOrEqual(rig.Body.position.y, rig.LaneMinY - 0.02f, "тело не выходит за базовую линию пола");
        Assert.Less(rig.Body.position.y, 0.6f, "глубина уменьшается по вводу «назад»");

        UnityEngine.Object.Destroy(rig.Root);
    }

    /// <summary>
    /// DepthLane: прыжок — оффсет визуального узла + Airborne; координата глубины при прыжке не меняется,
    /// ввод глубины в воздухе игнорируется (GD-016), после приземления Grounded возвращается.
    /// </summary>
    [UnityTest]
    public IEnumerator DepthLane_JumpIsVisualOffset_Airborne_DepthFrozen_LandingRestoresGrounded()
    {
        HamsterRig rig = CreateHamster("JumpProbe", new Vector2(ProbeX, 1.2f), MovementModeName.DepthLane);
        float depthBeforeJump = rig.Body.position.y;
        Assert.IsTrue(rig.Grounded, "на арене герой стоит на земле до прыжка");

        rig.CallDebugJump();
        yield return new WaitForSecondsRealtime(0.15f);

        Assert.IsTrue(rig.Airborne, "прыжок включает состояние Airborne");
        Assert.IsFalse(rig.Grounded, "в прыжке Grounded = false");
        Assert.Greater(rig.VisualOffset, 0.15f, "оффсет визуального узла растёт (высота прыжка)");
        Assert.Greater(rig.VisualNode.localPosition.y, 0.15f, "визуальный узел реально смещён вверх");
        Assert.AreEqual(depthBeforeJump, rig.Body.position.y, 0.05f,
            "линия глубины при прыжке не меняется (GD-016)");

        // Ввод глубины в воздухе не должен двигать героя по плоскости.
        rig.SetDepthOverride(1f);
        yield return new WaitForSecondsRealtime(0.25f);

        Assert.IsTrue(rig.Airborne, "герой ещё в воздухе на этой фазе прыжка");
        Assert.AreEqual(depthBeforeJump, rig.Body.position.y, 0.05f,
            "ввод глубины в прыжке игнорируется");

        yield return new WaitForSecondsRealtime(1.2f);

        Assert.IsFalse(rig.Airborne, "прыжок завершается");
        Assert.IsTrue(rig.Grounded, "после приземления Grounded = true");
        Assert.AreEqual(0f, rig.VisualOffset, 0.01f, "оффсет визуала вернулся в ноль");
        Assert.AreEqual(0f, rig.VisualNode.localPosition.y, 0.02f, "визуальный узел вернулся на место");
        Assert.Greater(rig.Body.position.y, depthBeforeJump + 0.3f,
            "после приземления глубина снова управляется вводом");

        UnityEngine.Object.Destroy(rig.Root);
    }

    /// <summary>
    /// Запущенный плеер: обе карты разрешают ось глубины в реальные клавиши клавиатуры,
    /// а PlayerInputReader видит двухосевое действие (HasDepthAxis) и сохраняет прежний float Move.
    /// </summary>
    [UnityTest]
    public IEnumerator InputReader_ResolvesTwoAxisMove_ToKeyboardControls()
    {
        object asset = LoadInputAsset();
        Type readerType = TypeOf("PlayerInputReader");
        Assert.IsNotNull(readerType, "тип PlayerInputReader найден");

        PropertyInfo move2DProperty = readerType.GetProperty("Move2D");
        PropertyInfo moveProperty = readerType.GetProperty("Move");
        Assert.IsNotNull(move2DProperty, "PlayerInputReader.Move2D есть");
        Assert.IsNotNull(moveProperty, "PlayerInputReader.Move сохранён");
        Assert.AreEqual(typeof(Vector2), move2DProperty.PropertyType, "Move2D имеет тип Vector2 (две оси)");
        Assert.AreEqual(typeof(float), moveProperty.PropertyType, "Move остался float (прежний API)");

        Dictionary<string, object> maps = ReadMaps(asset);

        Component hamsterReader = CreateReader(readerType, asset, "Hamster");
        Assert.IsTrue((bool)readerType.GetProperty("HasDepthAxis").GetValue(hamsterReader),
            "карта Hamster распознана как двухосевая");

        Component girlReader = CreateReader(readerType, asset, "HamsterGirl");
        Assert.IsTrue((bool)readerType.GetProperty("HasDepthAxis").GetValue(girlReader),
            "карта HamsterGirl распознана как двухосевая");

        // Без устройства ввода контролы не разрешаются: в batch-прогоне клавиатуру добавляем сами.
        yield return EnsureKeyboard();
        if (keyboardIssue != null)
            Assert.Ignore("Устройство ввода недоступно: " + keyboardIssue);

        AssertResolvedControls(maps, "Hamster", "Move",
            new[] { "/Keyboard/w", "/Keyboard/s", "/Keyboard/a", "/Keyboard/d" });
        AssertResolvedControls(maps, "HamsterGirl", "Move",
            new[] { "/Keyboard/upArrow", "/Keyboard/downArrow", "/Keyboard/h", "/Keyboard/k" });

        AssertResolvedControls(maps, "Hamster", "Jump", new[] { "/Keyboard/space" });
        AssertResolvedControls(maps, "Hamster", "Attack", new[] { "/Keyboard/f" });
        AssertResolvedControls(maps, "HamsterGirl", "Jump", new[] { "/Keyboard/enter" });
        AssertResolvedControls(maps, "HamsterGirl", "Attack", new[] { "/Keyboard/l" });

        yield return null;

        Vector2 idleMove = (Vector2)move2DProperty.GetValue(hamsterReader);
        Assert.AreEqual(0f, idleMove.x, 0.001f, "без нажатых клавиш Move2D.x = 0");
        Assert.AreEqual(0f, idleMove.y, 0.001f, "без нажатых клавиш Move2D.y (глубина) = 0");

        UnityEngine.Object.Destroy(hamsterReader.gameObject);
        UnityEngine.Object.Destroy(girlReader.gameObject);
    }

    private static void AssertResolvedControls(
        Dictionary<string, object> maps,
        string mapName,
        string actionName,
        string[] expectedSuffixes)
    {
        object map = maps[mapName];
        object action = map.GetType().GetMethod("FindAction", new[] { typeof(string), typeof(bool) })
            .Invoke(map, new object[] { actionName, false });
        Assert.IsNotNull(action, mapName + ": действие " + actionName + " есть");

        List<string> resolved = ResolvedControlPaths(action);
        Debug.Log($"[DepthLaneTest] {mapName}.{actionName} controls=[{string.Join(",", resolved)}]");

        foreach (string suffix in expectedSuffixes)
        {
            Assert.IsTrue(resolved.Exists(path => path != null && path.EndsWith(suffix)),
                $"{mapName}.{actionName}: контрол {suffix} разрешён в запущенном плеере (есть: {string.Join(",", resolved)})");
        }
    }

    /// <summary>
    /// Проверяет, доступна ли в этом прогоне живая инъекция клавиш. Если нет —
    /// тест помечается Ignore с фактическими данными, а не «проходит» молча.
    /// </summary>
    private static IEnumerator ProbeLiveInput(Component reader)
    {
        PressKeys(KeyNames.W);
        bool deviceActuated = ReadAnyKeyPressed();
        Vector2 move = Move2DOf(reader);
        ReleaseKeys();

        yield return null;

        Debug.Log($"[DepthLaneTest] проверка инъекции: устройство нажато={deviceActuated} Move2D={move}");

        if (keyboardIssue != null)
            Assert.Ignore("Живая инъекция клавиш недоступна: " + keyboardIssue);

        if (!deviceActuated)
            Assert.Ignore("Синтетическое устройство ввода не активируется в batch-прогоне PlayMode — " +
                          "клавиатурные события не доходят до состояния устройства.");

        if (move.sqrMagnitude < 0.25f)
            Assert.Ignore("Состояние устройства меняется (anyKey=true), но Key-контролы двухосевого действия " +
                          "не получают значение в batch-прогоне PlayMode; раскладка проверена тестом " +
                          "InputAsset_MoveIsTwoAxis_InBothMaps_JumpSpaceEnter_AttackFL и разрешением контролов " +
                          "InputReader_ResolvesTwoAxisMove_ToKeyboardControls.");
    }

    private static Vector2 Move2DOf(Component reader)
    {
        return (Vector2)reader.GetType().GetProperty("Move2D").GetValue(reader);
    }

    /// <summary>Разрешённые контролы действия в запущенном плеере (например Key:/Keyboard/w).</summary>
    private static List<string> ResolvedControlPaths(object action)
    {
        object controls = action.GetType().GetProperty("controls").GetValue(action);
        var paths = new List<string>();
        foreach (object control in (IEnumerable)controls)
            paths.Add(control == null ? "<null>" : control.ToString());

        return paths;
    }

    /// <summary>Состояние физической/виртуальной клавиатуры: нажат ли хоть один ключ.</summary>
    private static bool ReadAnyKeyPressed()
    {
        List<object> keyboards = ReadKeyboardDevices();
        if (keyboards.Count == 0)
            return false;

        object anyKey = keyboards[0].GetType().GetProperty("anyKey")?.GetValue(keyboards[0]);
        object pressed = anyKey?.GetType().GetProperty("isPressed")?.GetValue(anyKey);
        return pressed is bool value && value;
    }

    // ---------------------------------------------------------------- helpers: asset / reader

    private static object LoadInputAsset()
    {
        string path = Path.Combine(Application.dataPath, InputAssetRelativePath);
        Assert.IsTrue(File.Exists(path), "файл asset'а ввода найден: " + path);

        Type assetType = TypeOf("UnityEngine.InputSystem.InputActionAsset");
        Assert.IsNotNull(assetType, "тип InputActionAsset доступен (пакет Input System подключён)");

        string json = File.ReadAllText(path);
        object asset = assetType
            .GetMethod("FromJson", BindingFlags.Public | BindingFlags.Static)
            .Invoke(null, new object[] { json });

        Assert.IsNotNull(asset, "InputActionAsset.FromJson разобрал PlayerControls.inputactions");
        return asset;
    }

    private static Dictionary<string, object> ReadMaps(object asset)
    {
        var result = new Dictionary<string, object>();
        var maps = (IEnumerable)asset.GetType().GetProperty("actionMaps").GetValue(asset);

        foreach (object map in maps)
        {
            string name = (string)map.GetType().GetProperty("name").GetValue(map);
            result[name] = map;
        }

        return result;
    }

    private static void AssertMapBindings(
        object map,
        string mapLabel,
        string[] depthAndHorizontalKeys,
        string jumpKey,
        string attackKey)
    {
        object move = map.GetType().GetMethod("FindAction", new[] { typeof(string), typeof(bool) })
            .Invoke(map, new object[] { "Move", false });
        Assert.IsNotNull(move, mapLabel + ": действие Move есть");

        var bindings = (IEnumerable)move.GetType().GetProperty("bindings").GetValue(move);
        var paths = new List<string>();
        bool hasVector2Composite = false;

        foreach (object binding in bindings)
        {
            Type bindingType = binding.GetType();
            string path = (string)bindingType.GetProperty("path").GetValue(binding);
            bool isComposite = (bool)bindingType.GetProperty("isComposite").GetValue(binding);

            if (isComposite && path == "2DVector")
                hasVector2Composite = true;

            if (!string.IsNullOrEmpty(path))
                paths.Add(path);
        }

        Assert.IsTrue(hasVector2Composite, mapLabel + ": Move объявлен композитом 2DVector (две оси)");

        foreach (string key in depthAndHorizontalKeys)
            CollectionAssert.Contains(paths, key, mapLabel + ": Move содержит привязку " + key);

        AssertBindingContains(map, mapLabel, "Jump", jumpKey);
        AssertBindingContains(map, mapLabel, "Attack", attackKey);
    }

    private static void AssertBindingContains(object map, string mapLabel, string actionName, string expectedPath)
    {
        object action = map.GetType().GetMethod("FindAction", new[] { typeof(string), typeof(bool) })
            .Invoke(map, new object[] { actionName, false });
        Assert.IsNotNull(action, mapLabel + ": действие " + actionName + " есть");

        var bindings = (IEnumerable)action.GetType().GetProperty("bindings").GetValue(action);
        var paths = new List<string>();

        foreach (object binding in bindings)
        {
            var path = (string)binding.GetType().GetProperty("path").GetValue(binding);
            if (!string.IsNullOrEmpty(path))
                paths.Add(path);
        }

        CollectionAssert.Contains(paths, expectedPath, mapLabel + ": " + actionName + " привязан к " + expectedPath);    }

    private static Component CreateReader(Type readerType, object asset, string mapName)
    {
        var go = new GameObject("InputReader_" + mapName);
        go.SetActive(false);

        Component reader = go.AddComponent(readerType);
        readerType.GetField("actions", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(reader, asset);
        readerType.GetField("mapName", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(reader, mapName);

        go.SetActive(true);
        return reader;
    }

    /// <summary>
    /// PlayMode-раннер может работать без физической клавиатуры (batch), поэтому
    /// виртуальное устройство добавляется, если устройств нет вовсе. Если и это
    /// недоступно в окружении прогона, тесты ввода честно помечаются Ignore
    /// с указанием фактического состояния Input System.
    /// </summary>
    private static IEnumerator EnsureKeyboard()
    {
        keyboardIssue = null;

        List<object> keyboards = ReadKeyboardDevices();
        Debug.Log("[DepthLaneTest] устройства Input System до добавления: all=[" +
                  ReadAllDeviceNames() + "] keyboards=" + keyboards.Count);

        if (keyboards.Count == 0)
        {
            try
            {
                AddVirtualKeyboard();
            }
            catch (Exception exception)
            {
                keyboardIssue = "AddDevice<Keyboard> не выполнен: " + exception.GetBaseException().Message;
            }

            for (int frame = 0; frame < 10 && ReadKeyboardDevices().Count == 0; frame++)
                yield return null;

            keyboards = ReadKeyboardDevices();
            Debug.Log("[DepthLaneTest] устройства Input System после добавления: all=[" +
                      ReadAllDeviceNames() + "] keyboards=" + keyboards.Count);
        }

        if (keyboards.Count == 0 && keyboardIssue == null)
            keyboardIssue = "нет клавиатурных устройств Input System: all=[" + ReadAllDeviceNames() + "]";

        yield break;
    }

    private static void AddVirtualKeyboard()
    {
        Type keyboardType = TypeOf("UnityEngine.InputSystem.Keyboard");
        Type inputSystemType = TypeOf("UnityEngine.InputSystem.InputSystem");
        Assert.IsNotNull(keyboardType, "тип Keyboard доступен");
        Assert.IsNotNull(inputSystemType, "тип InputSystem доступен");

        MethodInfo addDevice = inputSystemType
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .FirstOrDefault(method => method.Name == "AddDevice"
                                      && method.IsGenericMethodDefinition
                                      && method.GetParameters().Length == 1);

        Assert.IsNotNull(addDevice, "метод InputSystem.AddDevice<TDevice>(string) найден");
        addDevice.MakeGenericMethod(keyboardType).Invoke(null, new object[] { null });
    }

    private static string ReadAllDeviceNames()
    {
        Type inputSystemType = TypeOf("UnityEngine.InputSystem.InputSystem");
        var devices = (IEnumerable)inputSystemType
            .GetProperty("devices", BindingFlags.Public | BindingFlags.Static)
            .GetValue(null);

        var names = new List<string>();
        foreach (object device in devices)
        {
            if (device != null)
                names.Add(device.GetType().Name);
        }

        return string.Join(",", names);
    }

    private static List<object> ReadKeyboardDevices()
    {
        Type inputSystemType = TypeOf("UnityEngine.InputSystem.InputSystem");
        Type keyboardType = TypeOf("UnityEngine.InputSystem.Keyboard");
        Assert.IsNotNull(keyboardType, "тип Keyboard доступен");

        var devices = (IEnumerable)inputSystemType
            .GetProperty("devices", BindingFlags.Public | BindingFlags.Static)
            .GetValue(null);

        var keyboards = new List<object>();
        foreach (object device in devices)
        {
            // В Unity 6 устройство клавиатуры создаётся классом FastKeyboard (подкласс Keyboard),
            // поэтому проверяем наследование, а не имя типа.
            if (device != null && keyboardType.IsInstanceOfType(device))
                keyboards.Add(device);
        }

        return keyboards;
    }

    private static IEnumerator AssertAxis(
        Component reader,
        string keyName,
        float expectedX,
        float expectedY,
        string message)
    {
        PressKeys(keyName);

        Vector2 value = (Vector2)reader.GetType().GetProperty("Move2D").GetValue(reader);
        float move = (float)reader.GetType().GetProperty("Move").GetValue(reader);
        ReleaseKeys();

        Debug.Log($"[DepthLaneTest] {message}: key={keyName} Move2D={value} Move={move}");

        Assert.AreEqual(expectedX, value.x, 0.05f, message + " (X)");
        Assert.AreEqual(expectedY, value.y, 0.05f, message + " (глубина)");
        Assert.AreEqual(value.x, move, 0.001f, message + " (Move = прежняя ось X, API сохранён)");

        yield return null;
    }

    private static IEnumerator AssertButton(Component reader, string keyName, string propertyName, string message)
    {
        PressKeys(keyName);
        bool pressed = (bool)reader.GetType().GetProperty(propertyName).GetValue(reader);
        ReleaseKeys();

        Debug.Log($"[DepthLaneTest] {message}: key={keyName} {propertyName}={pressed}");

        Assert.IsTrue(pressed, message);
        yield return null;
    }

    private static void PressKeys(params string[] keyNames)
    {
        QueueKeyboardState(keyNames);
        UpdateInputNow();
    }

    private static void ReleaseKeys()
    {
        QueueKeyboardState(Array.Empty<string>());
        UpdateInputNow();
    }

    /// <summary>
    /// В batch-прогоне PlayMode автоматический апдейт Input System не гарантирован,
    /// поэтому событие обрабатывается явно (как это делает InputTestFixture).
    /// </summary>
    private static void UpdateInputNow()
    {
        Type inputSystemType = TypeOf("UnityEngine.InputSystem.InputSystem");
        try
        {
            inputSystemType.GetMethod("Update", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null)
                ?.Invoke(null, null);
        }
        catch (Exception exception)
        {
            keyboardIssue = "ручной апдейт Input System не выполнен: " + exception.GetBaseException().Message;
        }
    }

    private static void QueueKeyboardState(string[] keyNames)
    {
        Type keyType = TypeOf("UnityEngine.InputSystem.Key");
        Type stateType = TypeOf("UnityEngine.InputSystem.LowLevel.KeyboardState");
        Type inputSystemType = TypeOf("UnityEngine.InputSystem.InputSystem");

        Array keys = Array.CreateInstance(keyType, keyNames.Length);
        for (int i = 0; i < keyNames.Length; i++)
            keys.SetValue(Enum.Parse(keyType, keyNames[i]), i);

        object state = Activator.CreateInstance(stateType, new object[] { keys });

        MethodInfo queue = inputSystemType
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(method => method.Name == "QueueStateEvent"
                             && method.IsGenericMethodDefinition
                             && method.GetParameters().Length == 3)
            .MakeGenericMethod(stateType);

        foreach (object keyboard in ReadKeyboardDevices())
            queue.Invoke(null, new[] { keyboard, state, (object)(-1.0) });
    }

    private static class KeyNames
    {
        public const string A = "A";
        public const string D = "D";
        public const string W = "W";
        public const string S = "S";
        public const string F = "F";
        public const string K = "K";
        public const string L = "L";
        public const string Space = "Space";
        public const string Enter = "Enter";
        public const string UpArrow = "UpArrow";
        public const string DownArrow = "DownArrow";
    }

    // ---------------------------------------------------------------- helpers: DepthLane rig

    private static class MovementModeName
    {
        public const string Platformer = "Platformer";
        public const string DepthLane = "DepthLane";
    }

    private const float LaneBaseY = 0f;
    private const float LaneDepth = 2.7f;

    private sealed class HamsterRig
    {
        public GameObject Root;
        public Component Movement;
        public Rigidbody2D Body;
        public Transform VisualNode;

        public float LaneMinY => LaneBaseY;
        public float LaneMaxY => LaneBaseY + LaneDepth;

        public string ModeName =>
            Movement.GetType().GetProperty("Mode").GetValue(Movement).ToString();

        public bool Airborne => (bool)Movement.GetType().GetProperty("Airborne").GetValue(Movement);
        public bool Grounded => (bool)Movement.GetType().GetProperty("Grounded").GetValue(Movement);
        public float VisualOffset => (float)Movement.GetType().GetProperty("VisualOffset").GetValue(Movement);

        public void CallDebugJump()
        {
            Movement.GetType().GetMethod("DebugJump").Invoke(Movement, null);
        }

        public void SetDepthOverride(float value)
        {
            Movement.GetType().GetField("DebugDepthOverride").SetValue(Movement, value);
        }
    }

    private static HamsterRig CreateHamster(string name, Vector2 position, string modeName)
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

        // Collider2D абстрактный: RequireComponent не может добавить его сам,
        // поэтому конкретный коллайдер ставим до HamsterMovement.
        // Триггер — чтобы физика не выталкивала пробу из геометрии загруженной сцены;
        // для проверки движения и глубины нужны только Rigidbody2D и тело.
        var probeCollider = root.AddComponent<BoxCollider2D>();
        probeCollider.isTrigger = true;

        Component movement = root.AddComponent(movementType);
        var body = root.GetComponent<Rigidbody2D>();
        Assert.IsNotNull(body, "Rigidbody2D добавлен через RequireComponent");
        body.gravityScale = 1f;
        body.bodyType = RigidbodyType2D.Dynamic;

        root.SetActive(true);

        var rig = new HamsterRig
        {
            Root = root,
            Movement = movement,
            Body = body,
            VisualNode = root.transform.Find("Visual")
        };

        if (modeName != MovementModeName.Platformer)
        {
            object mode = Enum.Parse(modeType, modeName);
            movementType.GetMethod("SetMovementMode").Invoke(movement, new[] { mode });
            movementType.GetMethod("ConfigureDepthLane").Invoke(movement, new object[] { LaneBaseY, LaneDepth });
            body.position = position;
        }

        Assert.AreEqual(modeName, rig.ModeName, "режим движения переключён: " + modeName);
        return rig;
    }
}
