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
    [Serializable]
    private class BindingIcon
    {
        public SettingsControllerControl control;
        public Sprite sprite;
    }

    [Header("Saving")]
    [SerializeField] private bool saveWithPlayerPrefs = true;
    [SerializeField] private string playerPrefsPrefix = "SettingsControllerBinding_";

    [Header("Binding Icons")]
    [SerializeField] private List<BindingIcon> icons = new List<BindingIcon>();
    [SerializeField] private Sprite defaultIcon;

    [Header("Binding Icon Layout")]
    [Tooltip("Override the icon layout defined in the controller binding row prefab.")]
    [SerializeField] private bool overrideIconLayout;
    [SerializeField] private Vector2 iconSize = new Vector2(150f, 150f);
    [SerializeField] private Vector2 iconPosition = new Vector2(60f, 0f);

    private readonly Dictionary<SettingsKeybindAction, SettingsControllerControl> bindings =
        new Dictionary<SettingsKeybindAction, SettingsControllerControl>();
    private bool initialized;

    public event Action BindingsChanged;

    private void Awake()
    {
        EnsureInitialized();
    }

    public SettingsControllerControl GetBinding(SettingsKeybindAction action)
    {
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
            case SettingsControllerControl.ButtonSouth: return "South Button";
            case SettingsControllerControl.ButtonEast: return "East Button";
            case SettingsControllerControl.ButtonWest: return "West Button";
            case SettingsControllerControl.ButtonNorth: return "North Button";
            case SettingsControllerControl.LeftShoulder: return "Left Shoulder";
            case SettingsControllerControl.RightShoulder: return "Right Shoulder";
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
            case SettingsControllerControl.LeftStickUp: return "Left Stick Up";
            case SettingsControllerControl.LeftStickDown: return "Left Stick Down";
            case SettingsControllerControl.LeftStickLeft: return "Left Stick Left";
            case SettingsControllerControl.LeftStickRight: return "Left Stick Right";
            case SettingsControllerControl.RightStickUp: return "Right Stick Up";
            case SettingsControllerControl.RightStickDown: return "Right Stick Down";
            case SettingsControllerControl.RightStickLeft: return "Right Stick Left";
            case SettingsControllerControl.RightStickRight: return "Right Stick Right";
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
            SettingsControllerControl control = GetDefaultBinding(action);
            string key = playerPrefsPrefix + action;
            if (saveWithPlayerPrefs && PlayerPrefs.HasKey(key))
            {
                int saved = PlayerPrefs.GetInt(key);
                if (Enum.IsDefined(typeof(SettingsControllerControl), saved))
                    control = (SettingsControllerControl)saved;
                else
                    Debug.LogWarning(name + ": Invalid saved controller binding for " + action + ".", this);
            }
            bindings[action] = control;
        }
        initialized = true;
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
            case SettingsKeybindAction.Attack: return SettingsControllerControl.RightShoulder;
            case SettingsKeybindAction.Parry: return SettingsControllerControl.LeftShoulder;
            case SettingsKeybindAction.Heal: return SettingsControllerControl.ButtonSouth;
            case SettingsKeybindAction.Remembrance: return SettingsControllerControl.RightTrigger;
            case SettingsKeybindAction.Vestige: return SettingsControllerControl.LeftTrigger;
            case SettingsKeybindAction.Interact: return SettingsControllerControl.ButtonNorth;
            default: return SettingsControllerControl.None;
        }
    }
}
