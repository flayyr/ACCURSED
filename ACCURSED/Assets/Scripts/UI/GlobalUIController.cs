using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-50)]
public class GlobalUIController : MonoBehaviour
{
    public static GlobalUIController Instance { get; private set; }

    [SerializeField] public GameObject Player;
    [SerializeField] private bool coordinateUI;

    private bool isOtherUIOpen;
    private readonly List<Screen> screens = new List<Screen>();
    private PlayerData blockedPlayer;
    private bool ownsPause;
    private float previousTimeScale;
    private int backFrame = -1;
    private int uiSortingLayerID = -1;

    private sealed class Screen
    {
        public UnityEngine.Object owner;
        public Action back;
        public Action confirm;
        public bool blocksControl;
        public bool pauses;
        public int openedFrame;
        public CanvasGroup group;
        public bool interactable;
        public bool blocksRaycasts;
        public bool ignoreParentGroups;
    }

    public static bool Coordinated => Instance != null && Instance.coordinateUI;
    public bool HasScreens => screens.Count != 0;
    public bool HasPause => ownsPause;
    public UnityEngine.Object FocusedOwner => screens.Count == 0 ? null : screens[screens.Count - 1].owner;

    public void SetGamePaused(bool paused)
    {
        float requestedScale = paused ? 0f : 1f;
        if (ownsPause)
        {
            previousTimeScale = requestedScale;
            Time.timeScale = 0f;
        }
        else
            Time.timeScale = requestedScale;
    }

    void Awake()
    {

        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        uiSortingLayerID = SortingLayer.NameToID("UI");
        if (uiSortingLayerID < 0)
        {
            Debug.LogError("GlobalUIController: The 'UI' sorting layer is not defined.");
            return;
        }

        foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            ApplyTopSortingLayer(canvas);

    }

    void Update()
    {
        if (!coordinateUI)
            return;

        RemoveDestroyedOwners();
        RefreshOwnership();
        if (!BackPressed())
        {
            if (screens.Count == 0 && InteractPressed() &&
                PersistentPlayer.Instance != null &&
                PersistentPlayer.Instance.TryGetComponent(out PlayerControllerNew player))
                player.TriggerCoordinatedInteract();
            else if (screens.Count != 0 && InteractPressed())
            {
                Screen current = screens[screens.Count - 1];
                if (current.openedFrame != Time.frameCount)
                    current.confirm?.Invoke();
            }
            return;
        }

        backFrame = Time.frameCount;
        if (screens.Count == 0)
        {
            if (EscMenuController.Instance != null)
                EscMenuController.Instance.OpenMenu();
            return;
        }

        Screen top = screens[screens.Count - 1];
        if (top.openedFrame != Time.frameCount)
            top.back?.Invoke();
    }

    public static bool BackPressed()
    {
        Gamepad gamepad = Gamepad.current;
        bool defaultCancel = Coordinated && Instance.HasScreens &&
            gamepad != null && gamepad.buttonEast.wasPressedThisFrame &&
            SettingsControllerBindingManager.GetRuntimeControl(SettingsKeybindAction.Interact) != gamepad.buttonEast;
        SettingsKeybind binding = SettingsKeybindManager.GetRuntimeBinding(SettingsKeybindAction.Menu);
        bool pointerBinding = binding.Trigger >= KeyCode.Mouse0 && binding.Trigger <= KeyCode.Mouse6;
        bool pointerOverUI = pointerBinding && EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject();
        return (!pointerOverUI && SettingsKeybindManager.WasRuntimeBindingPressed(SettingsKeybindAction.Menu)) ||
            SettingsControllerBindingManager.WasPressed(SettingsKeybindAction.Menu) ||
            defaultCancel;
    }

    public static bool ConfirmPressed()
    {
        if (Coordinated && Instance.backFrame == Time.frameCount)
            return false;
        SettingsKeybind binding = SettingsKeybindManager.GetRuntimeBinding(SettingsKeybindAction.Interact);
        bool pointerBinding = binding.Trigger >= KeyCode.Mouse0 && binding.Trigger <= KeyCode.Mouse6;
        bool pointerOverUI = pointerBinding && EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject();
        bool keyboardConfirm = !pointerOverUI &&
            SettingsKeybindManager.WasRuntimeBindingPressed(SettingsKeybindAction.Interact);
        Gamepad gamepad = Gamepad.current;
        bool defaultSubmit = gamepad != null && gamepad.buttonSouth.wasPressedThisFrame &&
            SettingsControllerBindingManager.GetRuntimeControl(SettingsKeybindAction.Menu) != gamepad.buttonSouth;
        return keyboardConfirm || SettingsControllerBindingManager.WasPressed(SettingsKeybindAction.Interact) ||
            Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
            Input.GetKeyDown(KeyCode.Space) || defaultSubmit;
    }

    public static bool InteractPressed()
    {
        return SettingsKeybindManager.WasRuntimeBindingPressed(SettingsKeybindAction.Interact) ||
            SettingsControllerBindingManager.WasPressed(SettingsKeybindAction.Interact);
    }

    public void Open(UnityEngine.Object owner, Action back, bool blocksControl, bool pauses, GameObject root,
        Action confirm = null)
    {
        if (owner == null)
            throw new ArgumentNullException(nameof(owner));

        Close(owner);
        if (root != null)
        {
            ApplyTopSortingLayer(root.GetComponentInParent<Canvas>());
            foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>(true))
                ApplyTopSortingLayer(canvas);
        }

        Screen screen = new Screen
        {
            owner = owner,
            back = back,
            confirm = confirm,
            blocksControl = blocksControl,
            pauses = pauses,
            openedFrame = Time.frameCount
        };
        if (root != null)
        {
            screen.group = root.GetComponent<CanvasGroup>();
            if (screen.group == null)
                screen.group = root.AddComponent<CanvasGroup>();
            screen.interactable = screen.group.interactable;
            screen.blocksRaycasts = screen.group.blocksRaycasts;
            screen.ignoreParentGroups = screen.group.ignoreParentGroups;
        }
        screens.Add(screen);
        RefreshFocus();
        RefreshOwnership();
    }

    private void ApplyTopSortingLayer(Canvas canvas)
    {
        if (canvas != null && canvas.renderMode != RenderMode.WorldSpace && uiSortingLayerID >= 0)
            canvas.sortingLayerID = uiSortingLayerID;
    }

    public void Close(UnityEngine.Object owner)
    {
        for (int i = screens.Count - 1; i >= 0; i--)
        {
            if (screens[i].owner != owner)
                continue;
            RestoreFocus(screens[i]);
            screens.RemoveAt(i);
        }
        RefreshFocus();
        RefreshOwnership();
    }

    public bool HasFocus(UnityEngine.Object owner)
    {
        return screens.Count != 0 && screens[screens.Count - 1].owner == owner;
    }

    public bool CanConfirm(UnityEngine.Object owner)
    {
        return HasFocus(owner) && screens[screens.Count - 1].openedFrame != Time.frameCount;
    }

    public bool ContainsFocus(Transform target)
    {
        if (screens.Count == 0 || target == null)
            return false;
        CanvasGroup group = screens[screens.Count - 1].group;
        return group != null && target.IsChildOf(group.transform);
    }

    private void RefreshFocus()
    {
        for (int i = 0; i < screens.Count; i++)
        {
            Screen screen = screens[i];
            if (screen.group == null)
                continue;
            bool focused = i == screens.Count - 1;
            screen.group.interactable = focused && screen.interactable;
            screen.group.blocksRaycasts = focused && screen.blocksRaycasts;
            // A nested top screen must remain interactive even when its parent is blocked.
            bool nested = focused && screens.Exists(other =>
                other != screen && other.group != null &&
                screen.group.transform.IsChildOf(other.group.transform));
            screen.group.ignoreParentGroups = nested || screen.ignoreParentGroups;
        }
    }

    private static void RestoreFocus(Screen screen)
    {
        if (screen.group == null)
            return;
        screen.group.interactable = screen.interactable;
        screen.group.blocksRaycasts = screen.blocksRaycasts;
        screen.group.ignoreParentGroups = screen.ignoreParentGroups;
    }

    private void RemoveDestroyedOwners()
    {
        for (int i = screens.Count - 1; i >= 0; i--)
        {
            if (screens[i].owner != null)
                continue;
            RestoreFocus(screens[i]);
            screens.RemoveAt(i);
        }
        RefreshFocus();
    }

    private void RefreshOwnership()
    {
        bool block = screens.Exists(screen => screen.blocksControl);
        PlayerData player = PersistentPlayer.playerDataInstance;
        if (blockedPlayer != player)
        {
            if (blockedPlayer != null)
                blockedPlayer.SetUIControlBlocked(false);
            blockedPlayer = player;
        }
        if (blockedPlayer != null)
            blockedPlayer.SetUIControlBlocked(block);

        bool pause = screens.Exists(screen => screen.pauses);
        if (pause && !ownsPause)
        {
            // Restore the prior scale only after the last UI pause owner releases it.
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            ownsPause = true;
        }
        else if (!pause && ownsPause)
        {
            Time.timeScale = previousTimeScale;
            ownsPause = false;
        }
    }

    private void OnDestroy()
    {
        if (Instance != this)
            return;
        foreach (Screen screen in screens)
            RestoreFocus(screen);
        screens.Clear();
        RefreshOwnership();
        Instance = null;
    }

    public bool CheckIfOtherUIOpen()
    {
        if (coordinateUI)
            return HasScreens;
        if (EscMenuController.Instance != null && EscMenuController.Instance.getIsOpen()
            || AspectController.Instance != null && AspectController.Instance.getIsOpen()
            || TravelMenuController.Instance != null && TravelMenuController.Instance.getIsOpen())
        {
            isOtherUIOpen = true;

            //|| !inventoryUI.activeSelf && !statusUI.activeSelf;

        }
        else { isOtherUIOpen = false; }
        return isOtherUIOpen;
    }
}
