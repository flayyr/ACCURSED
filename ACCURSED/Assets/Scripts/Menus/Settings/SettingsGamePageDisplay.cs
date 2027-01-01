using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SettingsGamePageDisplay : MonoBehaviour
{
    [SerializeField] private RectTransform contentRoot;
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private SettingsGamePageButton quitToTitleButton;
    [SerializeField] private SettingsGamePageButton quitToDesktopButton;
    [SerializeField] private string titleSceneName = "StartMenu";

    [Header("Quit Confirmation")]
    [SerializeField] private GameObject popupRoot;
    [SerializeField] private GameObject titleMessage;
    [SerializeField] private GameObject desktopMessage;
    [SerializeField] private Button cancelButton;
    [SerializeField] private Button confirmButton;
    [SerializeField] private ButtonHighlight cancelHighlight;
    [SerializeField] private ButtonHighlight confirmHighlight;

    private SettingsMenuNavigator navigator;
    private bool quitToDesktop;
    private bool confirmSelected;
    private bool stickActive;
    private int openedFrame = -1;
    private int closedFrame = -1;
    private bool hasBuilt;

    public bool BlocksMenuInput => IsConfirmationOpen || Time.frameCount == closedFrame;
    public bool IsConfirmationOpen => popupRoot != null && popupRoot.activeSelf;

    private void OnEnable()
    {
        if (!Application.isPlaying)
            return;

        if (!hasBuilt)
            BuildDisplay();
    }

    private void OnDisable()
    {
        if (IsConfirmationOpen)
            CloseConfirmation();
    }

    private void OnDestroy()
    {
        if (hasBuilt)
        {
            if (cancelButton != null)
                cancelButton.onClick.RemoveListener(OnCancelClicked);
            if (confirmButton != null)
                confirmButton.onClick.RemoveListener(ConfirmQuit);
        }
    }

    private void Update()
    {
        // A quit confirmation belongs to the settings owner and must not act behind another screen.
        if (GlobalUIController.Coordinated &&
            !(GlobalUIController.Instance.FocusedOwner is SettingsPrefabSpawner))
            return;

        if (!IsConfirmationOpen || Time.frameCount == openedFrame)
            return;

        if (!GlobalUIController.Coordinated && (Input.GetKeyDown(KeyCode.Escape) ||
            (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame))
           )
        {
            CancelConfirmation();
            return;
        }

        bool stickMoved = Gamepad.current != null &&
            (Mathf.Abs(Gamepad.current.leftStick.x.ReadValue()) > 0.5f ||
             Mathf.Abs(Gamepad.current.leftStick.y.ReadValue()) > 0.5f);
        // The confirmation popup keeps its own two-choice selection, but coordinated mode reads saved bindings.
        if ((GlobalUIController.Coordinated &&
             (SettingsKeybindManager.WasRuntimeBindingPressed(SettingsKeybindAction.MoveLeft) ||
              SettingsKeybindManager.WasRuntimeBindingPressed(SettingsKeybindAction.MoveRight) ||
              SettingsKeybindManager.WasRuntimeBindingPressed(SettingsKeybindAction.MoveForwards) ||
              SettingsKeybindManager.WasRuntimeBindingPressed(SettingsKeybindAction.MoveBackwards) ||
              SettingsControllerBindingManager.WasPressed(SettingsKeybindAction.MoveLeft) ||
              SettingsControllerBindingManager.WasPressed(SettingsKeybindAction.MoveRight) ||
              SettingsControllerBindingManager.WasPressed(SettingsKeybindAction.MoveForwards) ||
              SettingsControllerBindingManager.WasPressed(SettingsKeybindAction.MoveBackwards))) ||
            Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow) ||
            Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow) ||
            (stickMoved && !stickActive) ||
            (Gamepad.current != null && (Gamepad.current.dpad.left.wasPressedThisFrame ||
             Gamepad.current.dpad.right.wasPressedThisFrame || Gamepad.current.dpad.up.wasPressedThisFrame ||
             Gamepad.current.dpad.down.wasPressedThisFrame)))
        {
            SetConfirmationSelection(!confirmSelected);
        }
        stickActive = stickMoved;

        if (GlobalUIController.Coordinated ? GlobalUIController.ConfirmPressed() :
            Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
            Input.GetKeyDown(KeyCode.Space) ||
            (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame))
        {
            if (confirmSelected)
                ConfirmQuit();
            else
                CancelConfirmation();
        }
    }

    private void BuildDisplay()
    {
        navigator = GetComponentInParent<SettingsMenuNavigator>();
        if (contentRoot == null || scrollRect == null || navigator == null ||
            quitToTitleButton == null || quitToDesktopButton == null ||
            quitToTitleButton == quitToDesktopButton ||
            quitToTitleButton.transform.parent != contentRoot || quitToDesktopButton.transform.parent != contentRoot ||
            popupRoot == null || titleMessage == null || desktopMessage == null ||
            cancelButton == null || confirmButton == null || cancelButton == confirmButton ||
            cancelHighlight == null || confirmHighlight == null)
        {
            Debug.LogError(name + ": Assign the content, scroll view, quit buttons and confirmation popup under a settings navigator.", this);
            return;
        }

        foreach (Transform child in contentRoot)
        {
            if (child != quitToTitleButton.transform && child != quitToDesktopButton.transform)
                child.gameObject.SetActive(false);
        }

        quitToTitleButton.Initialize(() => OpenConfirmation(false));
        quitToDesktopButton.Initialize(() => OpenConfirmation(true));
        cancelButton.onClick.AddListener(OnCancelClicked);
        confirmButton.onClick.AddListener(ConfirmQuit);
        hasBuilt = true;
        StartCoroutine(RefreshNavigatorNextFrame());
    }

    private IEnumerator RefreshNavigatorNextFrame()
    {
        yield return null;
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(contentRoot);
        scrollRect.verticalNormalizedPosition = 1f;
        navigator.RefreshGeneratedOptions();
    }

    private void OpenConfirmation(bool desktop)
    {
        quitToDesktop = desktop;
        stickActive = Gamepad.current != null &&
            (Mathf.Abs(Gamepad.current.leftStick.x.ReadValue()) > 0.5f ||
             Mathf.Abs(Gamepad.current.leftStick.y.ReadValue()) > 0.5f);
        titleMessage.SetActive(!desktop);
        desktopMessage.SetActive(desktop);
        openedFrame = Time.frameCount;
        popupRoot.transform.SetAsLastSibling();
        popupRoot.SetActive(true);
        SetConfirmationSelection(false);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public bool CancelConfirmation()
    {
        if (!IsConfirmationOpen)
            return false;

        CloseConfirmation();
        return true;
    }

    private void OnCancelClicked()
    {
        CancelConfirmation();
    }

    private void CloseConfirmation()
    {
        closedFrame = Time.frameCount;
        popupRoot.SetActive(false);
    }

    private void ConfirmQuit()
    {
        if (!IsConfirmationOpen || Time.frameCount == openedFrame)
            return;

        if (quitToDesktop)
        {
            CloseConfirmation();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(titleSceneName))
        {
            Debug.LogError(name + ": Title scene '" + titleSceneName + "' is not in Build Settings.", this);
            return;
        }

        CloseConfirmation();
        navigator.CloseForSceneTransition();
        Time.timeScale = 1f;
        SceneManager.LoadScene(titleSceneName);
    }

    private void SetConfirmationSelection(bool confirm)
    {
        confirmSelected = confirm;
        cancelHighlight.SetKeyboardSelected(!confirm);
        confirmHighlight.SetKeyboardSelected(confirm);
    }
}
