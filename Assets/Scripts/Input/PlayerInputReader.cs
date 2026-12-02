using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Чьи устройства читает конкретный игрок.</summary>
public enum PlayerInputDeviceMode
{
    /// <summary>Любые устройства (прежнее поведение: клавиатура и геймпад).</summary>
    Any = 0,

    /// <summary>Только клавиатура (кооп «клавиатура + геймпад»).</summary>
    KeyboardOnly = 1,

    /// <summary>Только геймпад (GD-022).</summary>
    GamepadOnly = 2
}

/// <summary>
/// Читает ввод игрока из InputActionAsset. На префабе выбирается карта:
/// "Hamster" или "HamsterGirl". Пока asset не назначен, HamsterMovement
/// использует старые клавиши как fallback.
///
/// GD-017 (смена жанра на beat 'em up): действие "Move" карты — композит "2DVector".
/// X — поперёк экрана, Y — глубина (см. Docs/GAME_DESIGN_DECISIONS.md §9).
/// Публичный API и его имена сохранены: Move по-прежнему float (это X),
/// для глубины добавлено Move2D. Читатель сам определяет тип действия,
/// поэтому со старым asset'ом (1DAxis) он продолжает работать как раньше.
///
/// GD-022 (геймпад): в картах есть привязки Gamepad (стик, dpad, кнопки).
/// Если игрокам нужно разделить устройства (кооп «клавиатура + геймпад»),
/// режим устройства задаётся через <see cref="SetDeviceMode"/>: тогда читатель
/// клонирует asset и ставит binding mask по группе "Keyboard"/"Gamepad",
/// не ломая общий asset проекта.
/// </summary>
[DisallowMultipleComponent]
public class PlayerInputReader : MonoBehaviour
{
    [SerializeField] private InputActionAsset actions;
    [SerializeField] private string mapName = "Hamster";

    [Tooltip("Any — любые устройства; KeyboardOnly/GamepadOnly — только своё (кооп «клавиатура + геймпад»)")]
    [SerializeField] private PlayerInputDeviceMode deviceMode = PlayerInputDeviceMode.Any;

    private InputActionAsset sourceActions;
    private InputAction move;
    private InputAction jump;
    private InputAction attack;
    private InputAction interact;
    private InputAction throwAction;
    private InputAction superAction;
    private InputAction any;
    private InputActionMap map;

    /// <summary>Действие Move объявлено как 2DVector (есть ось глубины).</summary>
    private bool moveIsVector2;

    /// <summary>Режим устройства, который читает этот игрок.</summary>
    public PlayerInputDeviceMode DeviceMode => deviceMode;

    /// <summary>Ввод по горизонтали (X). Прежнее поведение: это ось поперёк экрана.</summary>
    public float Move => Move2D.x;

    /// <summary>
    /// Ввод по двум осям: X — поперёк экрана, Y — глубина (GD-017).
    /// Диагональ НЕ нормализуется: нажатие W не уменьшает скорость по X.
    /// Если asset ещё на 1DAxis, Y = 0 и поведение прежнее.
    /// </summary>
    public Vector2 Move2D
    {
        get
        {
            if (move == null)
                return Vector2.zero;

            if (moveIsVector2)
            {
                Vector2 value = move.ReadValue<Vector2>();
                return new Vector2(
                    Mathf.Clamp(value.x, -1f, 1f),
                    Mathf.Clamp(value.y, -1f, 1f)
                );
            }

            return new Vector2(Mathf.Clamp(move.ReadValue<float>(), -1f, 1f), 0f);
        }
    }

    /// <summary>Есть ли у карты ось глубины. Только для диагностики.</summary>
    public bool HasDepthAxis => moveIsVector2;

    public bool JumpPressed => jump != null && jump.WasPressedThisFrame();
    public bool JumpHeld => jump != null && jump.IsPressed();
    public bool JumpReleased => jump != null && jump.WasReleasedThisFrame();
    public bool AttackPressed => attack != null && attack.WasPressedThisFrame();
    public bool AttackHeld => attack != null && attack.IsPressed();
    public bool AttackReleased => attack != null && attack.WasReleasedThisFrame();
    public bool AnyPressed => any != null && any.WasPressedThisFrame();
    public bool InteractHeld => interact != null && interact.IsPressed();
    public bool ThrowPressed => throwAction != null && throwAction.WasPressedThisFrame();
    public bool SuperPressed => superAction != null && superAction.WasPressedThisFrame();

    private void Awake()
    {
        sourceActions = actions;
        ApplyDeviceMode();

        if (actions == null)
        {
            Debug.LogWarning("[PlayerInputReader] Не назначен InputActionAsset у " + name, this);
            return;
        }

        BindActions();
    }

    /// <summary>
    /// Переключает игрока на конкретное устройство (кооп «клавиатура + геймпад»).
    /// Работает и в рантайме: asset клонируется, привязки фильтруются группы
    /// "Keyboard"/"Gamepad", карта ввода перевключается.
    /// </summary>
    public void SetDeviceMode(PlayerInputDeviceMode mode)
    {
        if (deviceMode == mode)
            return;

        deviceMode = mode;

        if (sourceActions == null)
            sourceActions = actions;

        if (sourceActions == null)
            return;

        map?.Disable();
        ApplyDeviceMode();

        if (actions != null)
            BindActions();
    }

    private void ApplyDeviceMode()
    {
        if (sourceActions == null)
        {
            actions = null;
            return;
        }

        if (deviceMode == PlayerInputDeviceMode.Any)
        {
            actions = sourceActions;
            return;
        }

        actions = Instantiate(sourceActions);
        actions.bindingMask = new InputBinding
        {
            groups = deviceMode == PlayerInputDeviceMode.KeyboardOnly ? "Keyboard" : "Gamepad"
        };
    }

    private void BindActions()
    {
        map = actions.FindActionMap(mapName, false);
        if (map == null)
        {
            Debug.LogWarning("[PlayerInputReader] Нет карты " + mapName + " у " + name, this);
            return;
        }

        move = map.FindAction("Move", false);
        jump = map.FindAction("Jump", false);
        attack = map.FindAction("Attack", false);
        interact = map.FindAction("Interact", false);
        throwAction = map.FindAction("Throw", false);
        superAction = map.FindAction("Super", false);
        any = map.FindAction("Any", false);
        moveIsVector2 = HasVector2Composite(move);
        map.Enable();
    }

    /// <summary>
    /// Определяет ось глубины по самой карте, а не по ожидаемому типу контрола:
    /// так старый asset (композит 1DAxis) не ломается и не пишет ошибок чтения.
    /// </summary>
    private static bool HasVector2Composite(InputAction action)
    {
        if (action == null)
            return false;

        var bindings = action.bindings;
        for (int i = 0; i < bindings.Count; i++)
        {
            if (bindings[i].isComposite && bindings[i].path == "2DVector")
                return true;
        }

        return false;
    }

    /// <summary>Отключает карту ввода на время паузы и меню.</summary>
    public void SetInputEnabled(bool enabled)
    {
        if (map == null)
            return;

        if (enabled)
            map.Enable();
        else
            map.Disable();
    }

    private void OnEnable()
    {
        map?.Enable();
    }

    private void OnDisable()
    {
        map?.Disable();
    }
}
