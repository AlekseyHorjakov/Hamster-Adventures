using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Раскладка устройств для кооператива (GD-022): «клавиатура + геймпад».
///
/// В картах `Hamster`/`HamsterGirl` есть и клавиатурные, и геймпадные привязки
/// (группы "Keyboard" и "Gamepad"). По умолчанию оба героя читают любые устройства —
/// это прежнее поведение (кооп на одной клавиатуре). Как только нужен геймпад,
/// контроллер арены/сессии вызывает <see cref="ConfigureCoopWithGamepad"/>:
/// первый игрок остаётся на клавиатуре, второй переходит на геймпад.
///
/// Компонент можно повесить на объект сцены (Arena_Pilot) и заполнить ссылки вручную,
/// либо вызвать статический метод из кода загрузки уровня.
/// </summary>
[DisallowMultipleComponent]
public sealed class InputDeviceRouter : MonoBehaviour
{
    [Tooltip("Первый игрок — на клавиатуре")]
    [SerializeField] private PlayerInputReader keyboardPlayer;

    [Tooltip("Второй игрок — на геймпаде")]
    [SerializeField] private PlayerInputReader gamepadPlayer;

    [Tooltip("Применить раскладку автоматически в Start, если найден геймпад")]
    [SerializeField] private bool autoAssignOnStart;

    /// <summary>Геймпад подключён прямо сейчас.</summary>
    public static bool HasGamepad => Gamepad.current != null;

    private void Start()
    {
        if (!autoAssignOnStart)
            return;

        if (!ResolvePlayers())
            return;

        if (HasGamepad)
            ConfigureCoopWithGamepad(keyboardPlayer, gamepadPlayer);
        else
            ResetToAny(keyboardPlayer, gamepadPlayer);
    }

    /// <summary>Кооп «клавиатура + геймпад»: P1 только клавиатура, P2 только геймпад.</summary>
    public static void ConfigureCoopWithGamepad(PlayerInputReader keyboard, PlayerInputReader gamepad)
    {
        if (keyboard == null || gamepad == null)
            return;

        keyboard.SetDeviceMode(PlayerInputDeviceMode.KeyboardOnly);
        gamepad.SetDeviceMode(PlayerInputDeviceMode.GamepadOnly);
    }

    /// <summary>Возвращает прежнее поведение: оба игрока читают любые устройства.</summary>
    public static void ResetToAny(params PlayerInputReader[] readers)
    {
        if (readers == null)
            return;

        for (int i = 0; i < readers.Length; i++)
        {
            if (readers[i] != null)
                readers[i].SetDeviceMode(PlayerInputDeviceMode.Any);
        }
    }

    /// <summary>Раскладка уже применена: P1 на клавиатуре, P2 на геймпаде.</summary>
    public static bool IsKeyboardGamepadSplit(PlayerInputReader keyboard, PlayerInputReader gamepad)
    {
        return keyboard != null && gamepad != null &&
               keyboard.DeviceMode == PlayerInputDeviceMode.KeyboardOnly &&
               gamepad.DeviceMode == PlayerInputDeviceMode.GamepadOnly;
    }

    private bool ResolvePlayers()
    {
        if (keyboardPlayer != null && gamepadPlayer != null)
            return true;

        PlayerInputReader[] readers = FindObjectsByType<PlayerInputReader>(FindObjectsInactive.Exclude);

        for (int i = 0; i < readers.Length; i++)
        {
            PlayerInputReader reader = readers[i];

            if (reader == null)
                continue;

            if (keyboardPlayer == null && IsHamsterMap(reader))
                keyboardPlayer = reader;
            else if (gamepadPlayer == null && !IsHamsterMap(reader))
                gamepadPlayer = reader;
        }

        return keyboardPlayer != null && gamepadPlayer != null;
    }

    private static bool IsHamsterMap(PlayerInputReader reader)
    {
        // Первый игрок — тот, кто читает карту Hamster (префабы называются Hamster/HamsterGirl).
        return reader.name.StartsWith("Hamster") && !reader.name.StartsWith("HamsterGirl");
    }
}
