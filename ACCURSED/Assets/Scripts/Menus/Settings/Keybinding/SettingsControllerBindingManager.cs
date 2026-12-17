using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

public enum SettingsControllerControl
{
    None,
    ButtonSouth, ButtonEast, ButtonWest, ButtonNorth,
    LeftShoulder, RightShoulder, LeftTrigger, RightTrigger,
    LeftStickPress, RightStickPress, Start, Select,
    DpadUp, DpadDown, DpadLeft, DpadRight,
    LeftStickUp, LeftStickDown, LeftStickLeft, LeftStickRight,
    RightStickUp, RightStickDown, RightStickLeft, RightStickRight
}

public class SettingsControllerBindingManager : MonoBehaviour
{
    private const string DefaultPlayerPrefsPrefix = "SettingsControllerBinding_";

    [Serializable]
    private class BindingIcon
    {
        public SettingsControllerControl control;
        public Sprite sprite;
    }

    [Header("Saving")]
    [SerializeField] private bool saveWithPlayerPrefs = true;
    [SerializeField] private string playerPrefsPrefix = DefaultPlayerPrefsPrefix;

    [Header("Binding Icons")]
    [Tooltip("Assign a sprite to each controller control. Rows follow their current binding; missing sprites use Default Icon.")]
    [SerializeField] private List<BindingIcon> icons = new List<BindingIcon>();
    [SerializeField] private Sprite defaultIcon;

    [Header("Binding Icon Layout")]
    [Tooltip("Override the icon layout defined in the controller binding row prefab.")]
    [SerializeField] private bool overrideIconLayout;
    [SerializeField] private Vector2 iconSize = new Vector2(150f, 150f);
    [SerializeField] private Vector2 iconPosition = new Vector2(60f, 0f);

    private readonly Dictionary<SettingsKeybindAction, SettingsControllerControl> bindings =
        new Dictionary<SettingsKeybindAction, SettingsControllerControl>();
    private static readonly Dictionary<SettingsKeybindAction, SettingsControllerControl> runtimeBindings =
        new Dictionary<SettingsKeybindAction, SettingsControllerControl>();
    private static bool runtimeInitialized;
    private bool initialized;

    public event Action BindingsChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRuntimeBindings()
    {
        runtimeBindings.Clear();
        runtimeInitialized = false;
    }

    private void Awake()
    {
        EnsureInitialized();
    }

    public SettingsControllerControl GetBinding(SettingsKeybindAction action)
    {
#if UNITY_EDITOR
        if (!Application.IsPlaying(gameObject))
        {
            if (!Enum.IsDefined(typeof(SettingsKeybindAction), action))
                throw new ArgumentOutOfRangeException(nameof(action), action, "Unknown controller binding action.");
            return saveWithPlayerPrefs
                ? LoadSavedBinding(action, playerPrefsPrefix)
                : GetDefaultBinding(action);
        }
#endif
        EnsureInitialized();
        if (bindings.TryGetValue(action, out SettingsControllerControl control))
            return control;

        throw new ArgumentOutOfRangeException(nameof(action), action, "Unknown controller binding action.");
    }

    public void SetBinding(SettingsKeybindAction action, SettingsControllerControl control)
    {
        EnsureInitialized();
        if (!bindings.ContainsKey(action))
            throw new ArgumentOutOfRangeException(nameof(action), action, "Unknown controller binding action.");
        if (!Enum.IsDefined(typeof(SettingsControllerControl), control))
            throw new ArgumentOutOfRangeException(nameof(control), control, "Unknown controller control.");

        SettingsControllerControl previous = bindings[action];
        if (previous == control)
            return;

        if (control != SettingsControllerControl.None)
        {
            foreach (SettingsKeybindAction other in Enum.GetValues(typeof(SettingsKeybindAction)))
            {
                if (other != action && bindings[other] == control)
                {
                    bindings[other] = previous;
                    SaveBinding(other);
                    break;
                }
            }
        }

        bindings[action] = control;
        CopyRuntimeBindings();
        SaveBinding(action);
        if (saveWithPlayerPrefs)
            PlayerPrefs.Save();
        BindingsChanged?.Invoke();
    }

    public void RestoreDefaults()
    {
        EnsureInitialized();
        foreach (SettingsKeybindAction action in Enum.GetValues(typeof(SettingsKeybindAction)))
        {
            bindings[action] = GetDefaultBinding(action);
            SaveBinding(action);
        }

        CopyRuntimeBindings();
        if (saveWithPlayerPrefs)
            PlayerPrefs.Save();
        BindingsChanged?.Invoke();
    }

    public Sprite GetIcon(SettingsControllerControl control)
    {
        foreach (BindingIcon icon in icons)
        {
            if (icon != null && icon.control == control && icon.sprite != null)
                return icon.sprite;
        }
        return control == SettingsControllerControl.None ? null : defaultIcon;
    }

    public static ButtonControl GetRuntimeControl(SettingsKeybindAction action)
    {
        if (!runtimeInitialized)
        {
            foreach (SettingsKeybindAction entry in Enum.GetValues(typeof(SettingsKeybindAction)))
                runtimeBindings[entry] = LoadSavedBinding(entry, DefaultPlayerPrefsPrefix);
            runtimeInitialized = true;
        }

        if (!runtimeBindings.TryGetValue(action, out SettingsControllerControl control))
            throw new ArgumentOutOfRangeException(nameof(action), action, "Unknown controller binding action.");

        return GetControl(Gamepad.current, control);
    }

    public static bool WasPressed(SettingsKeybindAction action)
    {
        ButtonControl control = GetRuntimeControl(action);
        return control != null && control.wasPressedThisFrame;
    }

    public static bool IsHeld(SettingsKeybindAction action)
    {
        ButtonControl control = GetRuntimeControl(action);
        return control != null && control.isPressed;
    }

    public void ConfigureIconLayout(Image icon)
    {
        if (!overrideIconLayout || icon == null)
            return;

        icon.rectTransform.sizeDelta = iconSize;
        icon.rectTransform.anchoredPosition = iconPosition;
    }

    public static string GetDisplayName(SettingsControllerControl control)
    {
        switch (control)
        {
            case SettingsControllerControl.None: return "Unbound";
            case SettingsControllerControl.ButtonSouth: return "A";
            case SettingsControllerControl.ButtonEast: return "B";
            case SettingsControllerControl.ButtonWest: return "X";
            case SettingsControllerControl.ButtonNorth: return "Y";
            case SettingsControllerControl.LeftShoulder: return "Left Bumper";
            case SettingsControllerControl.RightShoulder: return "Right Bumper";
            case SettingsControllerControl.LeftTrigger: return "Left Trigger";
            case SettingsControllerControl.RightTrigger: return "Right Trigger";
            case SettingsControllerControl.LeftStickPress: return "Left Stick Press";
            case SettingsControllerControl.RightStickPress: return "Right Stick Press";
            case SettingsControllerControl.Start: return "Start";
            case SettingsControllerControl.Select: return "Select";
            case SettingsControllerControl.DpadUp: return "D-pad Up";
            case SettingsControllerControl.DpadDown: return "D-pad Down";
            case SettingsControllerControl.DpadLeft: return "D-pad Left";
            case SettingsControllerControl.DpadRight: return "D-pad Right";
            case SettingsControllerControl.LeftStickUp: return "Left Stick";
            case SettingsControllerControl.LeftStickDown: return "Left Stick";
            case SettingsControllerControl.LeftStickLeft: return "Left Stick";
            case SettingsControllerControl.LeftStickRight: return "Left Stick";
            case SettingsControllerControl.RightStickUp: return "Right Stick";
            case SettingsControllerControl.RightStickDown: return "Right Stick";
            case SettingsControllerControl.RightStickLeft: return "Right Stick";
            case SettingsControllerControl.RightStickRight: return "Right Stick";
            default: throw new ArgumentOutOfRangeException(nameof(control), control, "Unknown controller control.");
        }
    }

    public static ButtonControl GetControl(Gamepad gamepad, SettingsControllerControl control)
    {
        if (gamepad == null)
            return null;

        switch (control)
        {
            case SettingsControllerControl.ButtonSouth: return gamepad.buttonSouth;
            case SettingsControllerControl.ButtonEast: return gamepad.buttonEast;
            case SettingsControllerControl.ButtonWest: return gamepad.buttonWest;
            case SettingsControllerControl.ButtonNorth: return gamepad.buttonNorth;
            case SettingsControllerControl.LeftShoulder: return gamepad.leftShoulder;
            case SettingsControllerControl.RightShoulder: return gamepad.rightShoulder;
            case SettingsControllerControl.LeftTrigger: return gamepad.leftTrigger;
            case SettingsControllerControl.RightTrigger: return gamepad.rightTrigger;
            case SettingsControllerControl.LeftStickPress: return gamepad.leftStickButton;
            case SettingsControllerControl.RightStickPress: return gamepad.rightStickButton;
            case SettingsControllerControl.Start: return gamepad.startButton;
            case SettingsControllerControl.Select: return gamepad.selectButton;
            case SettingsControllerControl.DpadUp: return gamepad.dpad.up;
            case SettingsControllerControl.DpadDown: return gamepad.dpad.down;
            case SettingsControllerControl.DpadLeft: return gamepad.dpad.left;
            case SettingsControllerControl.DpadRight: return gamepad.dpad.right;
            case SettingsControllerControl.LeftStickUp: return gamepad.leftStick.up;
            case SettingsControllerControl.LeftStickDown: return gamepad.leftStick.down;
            case SettingsControllerControl.LeftStickLeft: return gamepad.leftStick.left;
            case SettingsControllerControl.LeftStickRight: return gamepad.leftStick.right;
            case SettingsControllerControl.RightStickUp: return gamepad.rightStick.up;
            case SettingsControllerControl.RightStickDown: return gamepad.rightStick.down;
            case SettingsControllerControl.RightStickLeft: return gamepad.rightStick.left;
            case SettingsControllerControl.RightStickRight: return gamepad.rightStick.right;
            case SettingsControllerControl.None: return null;
            default: throw new ArgumentOutOfRangeException(nameof(control), control, "Unknown controller control.");
        }
    }

    private void EnsureInitialized()
    {
        if (initialized)
            return;

        foreach (SettingsKeybindAction action in Enum.GetValues(typeof(SettingsKeybindAction)))
        {
            bindings[action] = saveWithPlayerPrefs
                ? LoadSavedBinding(action, playerPrefsPrefix)
                : GetDefaultBinding(action);
        }
        initialized = true;
        CopyRuntimeBindings();
    }

    private void CopyRuntimeBindings()
    {
        foreach (KeyValuePair<SettingsKeybindAction, SettingsControllerControl> binding in bindings)
            runtimeBindings[binding.Key] = binding.Value;
        runtimeInitialized = true;
    }

    private static SettingsControllerControl LoadSavedBinding(SettingsKeybindAction action, string prefix)
    {
        string key = prefix + action;
        if (!PlayerPrefs.HasKey(key))
            return GetDefaultBinding(action);

        int saved = PlayerPrefs.GetInt(key);
        if (Enum.IsDefined(typeof(SettingsControllerControl), saved))
            return (SettingsControllerControl)saved;

        Debug.LogWarning("Invalid saved controller binding for " + action + ".");
        return GetDefaultBinding(action);
    }

    private void SaveBinding(SettingsKeybindAction action)
    {
        if (saveWithPlayerPrefs)
            PlayerPrefs.SetInt(playerPrefsPrefix + action, (int)bindings[action]);
    }

    private static SettingsControllerControl GetDefaultBinding(SettingsKeybindAction action)
    {
        switch (action)
        {
            case SettingsKeybindAction.MoveForwards: return SettingsControllerControl.LeftStickUp;
            case SettingsKeybindAction.MoveBackwards: return SettingsControllerControl.LeftStickDown;
            case SettingsKeybindAction.MoveLeft: return SettingsControllerControl.LeftStickLeft;
            case SettingsKeybindAction.MoveRight: return SettingsControllerControl.LeftStickRight;
            case SettingsKeybindAction.Dodge: return SettingsControllerControl.ButtonEast;
            case SettingsKeybindAction.Sprint: return SettingsControllerControl.LeftStickPress;
            case SettingsKeybindAction.Walk: return SettingsControllerControl.DpadDown;
            case SettingsKeybindAction.Attack: return SettingsControllerControl.RightShoulder;
            case SettingsKeybindAction.Parry: return SettingsControllerControl.LeftShoulder;
            case SettingsKeybindAction.Heal: return SettingsControllerControl.ButtonNorth;
            case SettingsKeybindAction.UseItem: return SettingsControllerControl.ButtonWest;
            case SettingsKeybindAction.Remembrance: return SettingsControllerControl.RightTrigger;
            case SettingsKeybindAction.Vestige: return SettingsControllerControl.LeftTrigger;
            case SettingsKeybindAction.Interact: return SettingsControllerControl.ButtonSouth;
            case SettingsKeybindAction.Menu: return SettingsControllerControl.Start;
            case SettingsKeybindAction.HUD: return SettingsControllerControl.DpadUp;
            default: return SettingsControllerControl.None;
        }
    }
}
