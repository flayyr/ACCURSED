using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SettingsControllerBindingRow : SettingsMenuSelectable
{
    [SerializeField] private TMP_Text actionNameText;
    [SerializeField] private TMP_Text bindingText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Image bindingIcon;

    private SettingsControllerBindingManager manager;
    private SettingsKeybindAction action;
    private string displayName;
    private bool initialized;
    private bool listening;

    public void Initialize(SettingsKeybindAction assignedAction, string assignedDisplayName)
    {
        action = assignedAction;
        displayName = assignedDisplayName;
        initialized = true;
        FindReferences();
        if (manager == null || navigator == null)
            Debug.LogWarning(name + ": Controller binding row needs a manager and navigator in its parent hierarchy.", this);
        if (isActiveAndEnabled && manager != null)
        {
            manager.BindingsChanged -= RefreshDisplay;
            manager.BindingsChanged += RefreshDisplay;
        }
        RefreshDisplay();
    }

    private void OnEnable()
    {
        FindReferences();
        if (initialized && manager != null)
        {
            manager.BindingsChanged -= RefreshDisplay;
            manager.BindingsChanged += RefreshDisplay;
            RefreshDisplay();
        }
    }

    protected override void OnDisable()
    {
        if (manager != null)
            manager.BindingsChanged -= RefreshDisplay;
        if (listening && navigator != null)
            navigator.CancelControllerBindingListen(this);
        listening = false;
        SetSelected(false);
        base.OnDisable();
    }

    private void FindReferences()
    {
        if (manager == null)
            manager = GetComponentInParent<SettingsControllerBindingManager>();
        if (navigator == null)
            navigator = GetComponentInParent<SettingsMenuNavigator>();
    }

    public override void Activate()
    {
        FindReferences();
        if (!initialized || manager == null || navigator == null)
        {
            Debug.LogWarning(name + ": Controller binding row needs a manager and navigator.", this);
            return;
        }
        navigator.StartControllerBindingListen(this);
    }

    public override void OnPointerEnter(PointerEventData eventData)
    {
        if (navigator == null)
            FindReferences();
        if (navigator != null && !navigator.IsListeningForBinding && !navigator.IsAdjustingSlider)
            navigator.SelectOptionByMouse(this);
    }

    public override void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;
        FindReferences();
        if (navigator != null && navigator.IsListeningForBinding)
            return;
        base.OnPointerClick(eventData);
    }

    public void SetListening(bool value)
    {
        listening = value;
        if (statusText != null)
            statusText.text = value ? "Press a control; hold East to cancel" : "";
        RefreshDisplay();
    }

    public void ApplyBinding(SettingsControllerControl control)
    {
        if (manager == null)
        {
            Debug.LogWarning(name + ": Cannot apply a controller binding without a manager.", this);
            return;
        }
        manager.SetBinding(action, control);
    }

    private void RefreshDisplay()
    {
        if (!initialized || manager == null)
            return;

        SettingsControllerControl control = manager.GetBinding(action);
        if (actionNameText != null)
            actionNameText.text = string.IsNullOrWhiteSpace(displayName) ? action.ToString() : displayName;
        if (bindingText != null)
            bindingText.text = listening ? "..." : SettingsControllerBindingManager.GetDisplayName(control);
        if (bindingIcon != null)
        {
            manager.ConfigureIconLayout(bindingIcon);
            bindingIcon.sprite = listening ? null : manager.GetIcon(control);
            bindingIcon.enabled = bindingIcon.sprite != null;
        }
    }
}
