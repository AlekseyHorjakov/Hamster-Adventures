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
/// T-0055: геймпад Xbox-layout (GD-022) в обеих картах без поломки клавиатуры.
/// Проверяется раскладка asset'а (группы Keyboard/Gamepad), маршрутизация устройства
/// в PlayerInputReader (binding mask) и раскладка кооператива «клавиатура + геймпад».
/// </summary>
public sealed class InputGamepadPlayModeTests
{
    private const string InputAssetRelativePath = "Input/PlayerControls.inputactions";

    private static Type TypeOf(string name)
    {
        return AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType(name, false))
            .FirstOrDefault(type => type != null);
    }

    /// <summary>Обе карты: геймпад на Move/Jump/Attack, клавиатура сохранена.</summary>
    [Test]
    public void InputAsset_HasGamepadAndKeyboardBindings_InBothMaps()
    {
        object asset = LoadInputAsset();
        Dictionary<string, object> maps = ReadMaps(asset);

        foreach (string mapName in new[] { "Hamster", "HamsterGirl" })
        {
            Assert.IsTrue(maps.ContainsKey(mapName), "карта " + mapName + " есть");

            List<string> move = BindingPaths(maps[mapName], "Move");
            CollectionAssert.Contains(move, "<Gamepad>/leftStick", mapName + ": Move читает левый стик");
            CollectionAssert.Contains(move, "<Gamepad>/dpad", mapName + ": Move читает dpad");

            List<string> jump = BindingPaths(maps[mapName], "Jump");
            CollectionAssert.Contains(jump, "<Gamepad>/buttonSouth", mapName + ": прыжок на A (buttonSouth)");

            List<string> attack = BindingPaths(maps[mapName], "Attack");
            CollectionAssert.Contains(attack, "<Gamepad>/buttonWest", mapName + ": атака на X (buttonWest)");
        }

        CollectionAssert.Contains(BindingPaths(maps["Hamster"], "Move"), "<Keyboard>/w",
            "P1: клавиатура W сохранена");
        CollectionAssert.Contains(BindingPaths(maps["Hamster"], "Jump"), "<Keyboard>/space",
            "P1: пробел не потерян");
        CollectionAssert.Contains(BindingPaths(maps["HamsterGirl"], "Move"), "<Keyboard>/k",
            "P2: клавиатура K сохранена");
        CollectionAssert.Contains(BindingPaths(maps["HamsterGirl"], "Jump"), "<Keyboard>/enter",
            "P2: Enter не потерян");
        CollectionAssert.Contains(BindingPaths(maps["HamsterGirl"], "Move"), "<Keyboard>/upArrow",
            "P2: стрелки не потеряны");
    }

    /// <summary>
    /// Маршрутизация устройства: в режиме GamepadOnly клавиатурные контролы отфильтрованы,
    /// в режиме KeyboardOnly — клавиатура работает, в Any — прежнее поведение.
    /// </summary>
    [UnityTest]
    public IEnumerator Reader_DeviceMode_FiltersBindingsByGroup()
    {
        object asset = LoadInputAsset();
        Type readerType = TypeOf("PlayerInputReader");
        Assert.IsNotNull(readerType, "тип PlayerInputReader найден");

        Component anyReader = CreateReader(readerType, asset, "Hamster", "Hamster");
        yield return EnsureKeyboardDevice();
        yield return null;

        List<string> anyControls = ResolvedMoveControls(anyReader);
        Debug.Log($"[GamepadTest] Any: [{string.Join(",", anyControls)}]");
        Assert.IsTrue(anyControls.Exists(path => path != null && path.Contains("/Keyboard/")),
            "Any: клавиатура участвует (прежнее поведение)");

        anyReader.GetType().GetMethod("SetDeviceMode")
            .Invoke(anyReader, new object[] { Enum.Parse(TypeOf("PlayerInputDeviceMode"), "GamepadOnly") });
        yield return null;

        List<string> gamepadControls = ResolvedMoveControls(anyReader);
        Debug.Log($"[GamepadTest] GamepadOnly: [{string.Join(",", gamepadControls)}]");
        Assert.IsFalse(gamepadControls.Exists(path => path != null && path.Contains("/Keyboard/")),
            "GamepadOnly: клавиатурные привязки отфильтрованы binding mask");

        UnityEngine.Object.Destroy(anyReader.gameObject);
    }

    /// <summary>Раскладка кооператива: P1 остаётся на клавиатуре, P2 уходит на геймпад.</summary>
    [UnityTest]
    public IEnumerator Router_SplitsKeyboardAndGamepadForCoop()
    {
        object asset = LoadInputAsset();
        Type readerType = TypeOf("PlayerInputReader");
        Type routerType = TypeOf("InputDeviceRouter");
        Assert.IsNotNull(readerType, "тип PlayerInputReader найден");
        Assert.IsNotNull(routerType, "тип InputDeviceRouter найден");

        Component first = CreateReader(readerType, asset, "Hamster", "Hamster");
        Component second = CreateReader(readerType, asset, "HamsterGirl", "HamsterGirl");
        yield return null;

        routerType.GetMethod("ConfigureCoopWithGamepad", BindingFlags.Public | BindingFlags.Static)
            .Invoke(null, new object[] { first, second });
        yield return null;

        Assert.AreEqual("KeyboardOnly", DeviceModeOf(first), "P1 переведён на клавиатуру");
        Assert.AreEqual("GamepadOnly", DeviceModeOf(second), "P2 переведён на геймпад");
        Assert.IsTrue((bool)routerType.GetMethod("IsKeyboardGamepadSplit", BindingFlags.Public | BindingFlags.Static)
            .Invoke(null, new object[] { first, second }), "раскладка «клавиатура + геймпад» подтверждена");

        Array readers = Array.CreateInstance(readerType, 2);
        readers.SetValue(first, 0);
        readers.SetValue(second, 1);

        routerType.GetMethod("ResetToAny", BindingFlags.Public | BindingFlags.Static)
            .Invoke(null, new object[] { readers });
        yield return null;

        Assert.AreEqual("Any", DeviceModeOf(first), "сброс вернул прежнее поведение P1");
        Assert.AreEqual("Any", DeviceModeOf(second), "сброс вернул прежнее поведение P2");

        UnityEngine.Object.Destroy(first.gameObject);
        UnityEngine.Object.Destroy(second.gameObject);
    }

    // ---------------------------------------------------------------- helpers

    private static string DeviceModeOf(Component reader)
    {
        return reader.GetType().GetProperty("DeviceMode").GetValue(reader).ToString();
    }

    private static object LoadInputAsset()
    {
        string path = Path.Combine(Application.dataPath, InputAssetRelativePath);
        Assert.IsTrue(File.Exists(path), "файл asset'а ввода найден: " + path);

        Type assetType = TypeOf("UnityEngine.InputSystem.InputActionAsset");
        Assert.IsNotNull(assetType, "тип InputActionAsset доступен");

        return assetType.GetMethod("FromJson", BindingFlags.Public | BindingFlags.Static)
            .Invoke(null, new object[] { File.ReadAllText(path) });
    }

    private static Dictionary<string, object> ReadMaps(object asset)
    {
        var result = new Dictionary<string, object>();
        var maps = (IEnumerable)asset.GetType().GetProperty("actionMaps").GetValue(asset);

        foreach (object map in maps)
            result[(string)map.GetType().GetProperty("name").GetValue(map)] = map;

        return result;
    }

    private static List<string> BindingPaths(object map, string actionName)
    {
        object action = map.GetType().GetMethod("FindAction", new[] { typeof(string), typeof(bool) })
            .Invoke(map, new object[] { actionName, false });
        Assert.IsNotNull(action, "действие " + actionName + " есть");

        var bindings = (IEnumerable)action.GetType().GetProperty("bindings").GetValue(action);
        var paths = new List<string>();

        foreach (object binding in bindings)
        {
            var path = (string)binding.GetType().GetProperty("path").GetValue(binding);
            if (!string.IsNullOrEmpty(path))
                paths.Add(path);
        }

        return paths;
    }

    /// <summary>
    /// Контролы действия Move, которые реально использует читатель (после binding mask).
    /// Смотрим именно внутреннее действие читателя: в режиме устройства он клонирует asset.
    /// </summary>
    private static List<string> ResolvedMoveControls(Component reader)
    {
        object move = reader.GetType().GetField("move", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(reader);

        Assert.IsNotNull(move, "у читателя найдено действие Move");

        var controls = (IEnumerable)move.GetType().GetProperty("controls").GetValue(move);
        var paths = new List<string>();

        foreach (object control in controls)
            paths.Add(control == null ? "<null>" : control.ToString());

        return paths;
    }

    /// <summary>
    /// В headless-прогоне клавиатурных устройств может не быть: без устройства
    /// привязки не разрешаются в контролы. Добавляем виртуальную клавиатуру.
    /// </summary>
    private static IEnumerator EnsureKeyboardDevice()
    {
        Type keyboardType = TypeOf("UnityEngine.InputSystem.Keyboard");
        Type inputSystemType = TypeOf("UnityEngine.InputSystem.InputSystem");
        Assert.IsNotNull(keyboardType, "тип Keyboard доступен");
        Assert.IsNotNull(inputSystemType, "тип InputSystem доступен");

        bool hasKeyboard = false;
        var devices = (IEnumerable)inputSystemType
            .GetProperty("devices", BindingFlags.Public | BindingFlags.Static).GetValue(null);

        foreach (object device in devices)
        {
            if (device != null && keyboardType.IsInstanceOfType(device))
            {
                hasKeyboard = true;
                break;
            }
        }

        if (hasKeyboard)
            yield break;

        MethodInfo addDevice = inputSystemType
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .FirstOrDefault(method => method.Name == "AddDevice"
                                      && method.IsGenericMethodDefinition
                                      && method.GetParameters().Length == 1);

        Assert.IsNotNull(addDevice, "метод InputSystem.AddDevice<TDevice>(string) найден");
        addDevice.MakeGenericMethod(keyboardType).Invoke(null, new object[] { null });

        yield return null;
    }

    private static Component CreateReader(Type readerType, object asset, string mapName, string objectName)
    {
        var go = new GameObject(objectName);
        go.SetActive(false);

        Component reader = go.AddComponent(readerType);
        readerType.GetField("actions", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(reader, asset);
        readerType.GetField("mapName", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(reader, mapName);

        go.SetActive(true);
        return reader;
    }
}
