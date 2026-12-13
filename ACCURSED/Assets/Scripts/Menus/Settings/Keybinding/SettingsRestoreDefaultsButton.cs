using UnityEngine;
using UnityEngine.InputSystem;

public class SettingsRestoreDefaultsButton : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SettingsKeybindManager keybindManager;
    [SerializeField] private SettingsControllerBindingManager controllerBindingManager;
    [SerializeField] private bool restoreControllerBindings;
    [SerializeField] private bool restoreBindingsForActivePage;
    [SerializeField] private SettingsMenuNavigator menuNavigator;

    // input system
    public bool isPressed { get; }

    private void Awake()
    {
        if (keybindManager == null)
            keybindManager = GetComponentInParent<SettingsKeybindManager>();

        if (menuNavigator == null)
            menuNavigator = GetComponentInParent<SettingsMenuNavigator>();

        if (controllerBindingManager == null)
            controllerBindingManager = GetComponentInParent<SettingsControllerBindingManager>();
    }

    private void Update()
    {
        if (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame)
        {
            RestoreDefaults();
        }
    }
    
    public void RestoreDefaults()
    {
        // Nothing else can be clicked while a keybind is waiting
        // for a new input.
        if (menuNavigator != null &&
            (menuNavigator.IsListeningForBinding || menuNavigator.ControllerBindingHandledThisFrame))
        {
            return;
        }

        if (restoreBindingsForActivePage && menuNavigator == null)
        {
            Debug.LogWarning(name + ": Cannot determine the active settings page without a navigator.", this);
            return;
        }

        bool restoreController = restoreBindingsForActivePage
            ? menuNavigator.IsControllerBindingPageActive
            : restoreControllerBindings;

        if (restoreController)
        {
            if (controllerBindingManager != null)
                controllerBindingManager.RestoreDefaults();
            else
                Debug.LogWarning(name + ": Controller binding manager was not found.", this);
        }
        else if (keybindManager != null)
        {
            keybindManager.RestoreDefaults();
        }
        else
            Debug.LogWarning(name + ": Keybind manager was not found.", this);
    }
}