using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
 
public class EscMenuNavigation : MonoBehaviour
{
    [SerializeField, Min(0f)] private float navigationCooldown = 0.25f;

    private readonly List<Button> buttons = new List<Button>();
    private readonly List<RaycastResult> raycastResults = new List<RaycastResult>();
    private Button selected;
    private float nextNavigationTime;
    private int enabledFrame;
    private Vector3 lastMousePosition;
    private UIPointerSubscriptions pointerSubscriptions;

    private void OnEnable()
    {
        buttons.Clear();
        foreach (Transform child in transform)
        {
            Button button = child.GetComponent<Button>();
            if (button != null)
                buttons.Add(button);
        }

        UINavigationInput.Acquire(this);
        if (GlobalUIController.Coordinated)
        {
            if (pointerSubscriptions == null)
                pointerSubscriptions = new UIPointerSubscriptions(OnPointerEntered);
            foreach (Button button in buttons)
                pointerSubscriptions.Watch(button);
        }
        enabledFrame = Time.frameCount;
        nextNavigationTime = 0f;
        lastMousePosition = Input.mousePosition;
        selected = null;

        foreach (Button button in buttons)
        {
            if (IsAvailable(button))
            {
                Select(button);
                break;
            }
        }

        if (selected == null)
            Debug.LogWarning("EscMenuNavigation: No available menu buttons were found.", this);
    }

    private void Start()
    {
        if (selected != null)
            SetHighlight(selected, true);
    }

    private void OnDisable()
    {
        if (pointerSubscriptions != null)
            pointerSubscriptions.Clear();
        SetHighlight(selected, false);
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem != null && eventSystem.currentSelectedGameObject != null &&
            eventSystem.currentSelectedGameObject.transform.IsChildOf(transform))
            eventSystem.SetSelectedGameObject(null);

        UINavigationInput.Release(this);
    }

    private void Update()
    {
        UINavigationInput.EnsureEventSystem();
        if (!UINavigationInput.HasFocus(this) || Time.frameCount == enabledFrame)
            return;

        if (!GlobalUIController.Coordinated &&
            (Input.mousePosition != lastMousePosition || Input.GetMouseButtonDown(0) ||
             Input.GetMouseButtonDown(1)))
        {
            lastMousePosition = Input.mousePosition;
            SelectUnderPointer();
        }

        if (Time.unscaledTime >= nextNavigationTime)
        {
            int direction = UINavigationInput.Up() ? -1 :
                UINavigationInput.Down() ? 1 : 0;
            if (direction != 0 && SelectNeighbor(direction))
                nextNavigationTime = Time.unscaledTime + navigationCooldown;
        }

        if (UINavigationInput.Submit() && IsAvailable(selected))
            selected.onClick.Invoke();
    }

    private void OnPointerEntered(Button button)
    {
        if (UINavigationInput.HasFocus(this) && buttons.Contains(button) && IsAvailable(button))
            Select(button);
    }

    private bool SelectNeighbor(int direction)
    {
        int index = buttons.IndexOf(selected);
        for (int step = 1; step <= buttons.Count; step++)
        {
            int nextIndex = (index + direction * step + buttons.Count * 2) % buttons.Count;
            Button candidate = buttons[nextIndex];
            if (candidate != selected && IsAvailable(candidate))
            {
                Select(candidate);
                return true;
            }
        }

        return false;
    }

    private void SelectUnderPointer()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
            return;

        raycastResults.Clear();
        eventSystem.RaycastAll(new PointerEventData(eventSystem) { position = Input.mousePosition }, raycastResults);
        if (raycastResults.Count == 0)
            return;

        Button button = raycastResults[0].gameObject.GetComponentInParent<Button>();
        if (buttons.Contains(button) && IsAvailable(button))
            Select(button);
    }

    private void Select(Button button)
    {
        SetHighlight(selected, false);
        selected = button;
        SetHighlight(selected, true);

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

    private static bool IsAvailable(Button button)
    {
        return button != null && button.gameObject.activeInHierarchy && button.IsInteractable();
    }

    private static void SetHighlight(Button button, bool selected)
    {
        if (button == null)
            return;

        ButtonHighlight highlight = button.GetComponent<ButtonHighlight>();
        if (highlight != null)
            highlight.SetKeyboardSelected(selected);
    }
}

internal static class UINavigationInput
{
    private static readonly List<MonoBehaviour> owners = new List<MonoBehaviour>();
    private static EventSystem eventSystem;
    private static bool previousNavigationEvents;

    public static bool Up()
    {
        Gamepad gamepad = Gamepad.current;
        return (GlobalUIController.Coordinated &&
            (SettingsKeybindManager.WasRuntimeBindingPressed(SettingsKeybindAction.MoveForwards) ||
             SettingsControllerBindingManager.WasPressed(SettingsKeybindAction.MoveForwards))) ||
            Input.GetKeyDown(KeyCode.UpArrow) ||
            (gamepad != null && (gamepad.leftStick.up.ReadValue() > 0.5f || gamepad.dpad.up.wasPressedThisFrame));
    }

    public static bool Down()
    {
        Gamepad gamepad = Gamepad.current;
        return (GlobalUIController.Coordinated &&
            (SettingsKeybindManager.WasRuntimeBindingPressed(SettingsKeybindAction.MoveBackwards) ||
             SettingsControllerBindingManager.WasPressed(SettingsKeybindAction.MoveBackwards))) ||
            Input.GetKeyDown(KeyCode.DownArrow) ||
            (gamepad != null && (gamepad.leftStick.down.ReadValue() > 0.5f || gamepad.dpad.down.wasPressedThisFrame));
    }

    public static bool Left()
    {
        Gamepad gamepad = Gamepad.current;
        return (GlobalUIController.Coordinated &&
            (SettingsKeybindManager.WasRuntimeBindingPressed(SettingsKeybindAction.MoveLeft) ||
             SettingsControllerBindingManager.WasPressed(SettingsKeybindAction.MoveLeft))) ||
            Input.GetKeyDown(KeyCode.LeftArrow) ||
            (gamepad != null && (gamepad.leftStick.left.ReadValue() > 0.5f || gamepad.dpad.left.wasPressedThisFrame));
    }

    public static bool Right()
    {
        Gamepad gamepad = Gamepad.current;
        return (GlobalUIController.Coordinated &&
            (SettingsKeybindManager.WasRuntimeBindingPressed(SettingsKeybindAction.MoveRight) ||
             SettingsControllerBindingManager.WasPressed(SettingsKeybindAction.MoveRight))) ||
            Input.GetKeyDown(KeyCode.RightArrow) ||
            (gamepad != null && (gamepad.leftStick.right.ReadValue() > 0.5f || gamepad.dpad.right.wasPressedThisFrame));
    }

    public static bool Submit()
    {
        if (GlobalUIController.Coordinated)
            return GlobalUIController.ConfirmPressed();

        Gamepad gamepad = Gamepad.current;
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
            Input.GetKeyDown(KeyCode.Space) || (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame);
    }

    public static void Acquire(MonoBehaviour owner)
    {
        owners.Remove(owner);
        owners.Add(owner);
        EnsureEventSystem();
    }

    public static void Release(MonoBehaviour owner)
    {
        owners.Remove(owner);
        if (owners.Count != 0)
            return;

        if (eventSystem != null)
            eventSystem.sendNavigationEvents = previousNavigationEvents;

        eventSystem = null;
    }

    public static bool HasFocus(MonoBehaviour owner)
    {
        return owners.Count > 0 && owners[owners.Count - 1] == owner &&
            (!GlobalUIController.Coordinated || GlobalUIController.Instance.ContainsFocus(owner.transform));
    }

    public static void EnsureEventSystem()
    {
        EventSystem current = EventSystem.current;
        if (eventSystem == current)
            return;

        if (eventSystem != null)
            eventSystem.sendNavigationEvents = previousNavigationEvents;

        eventSystem = current;
        if (eventSystem != null)
        {
            previousNavigationEvents = eventSystem.sendNavigationEvents;
            eventSystem.sendNavigationEvents = false;
        }
    }
}
