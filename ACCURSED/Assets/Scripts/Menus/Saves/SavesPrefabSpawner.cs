using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class SavesPrefabSpawner : MonoBehaviour
{
    [SerializeField] private GameObject savesPrefab;
    [SerializeField] private StartMenuManager startMenuManager;
    [SerializeField] private bool closeWithEscape = true;

    private GameObject savesInstance;
    private Coroutine openingRoutine;
    private bool isOpen;

    public bool IsOpen => isOpen;

    public void OpenSaves()
    {
        if (isOpen)
            return;

        if (savesPrefab == null || savesPrefab.GetComponent<Canvas>() == null ||
            savesPrefab.GetComponent<CanvasScaler>() == null)
        {
            Debug.LogError("SavesPrefabSpawner requires a saves prefab with its own Canvas and CanvasScaler.", this);
            return;
        }

        if (startMenuManager == null)
            startMenuManager = FindFirstObjectByType<StartMenuManager>();

        isOpen = true;

        if (startMenuManager != null)
            startMenuManager.SetSettingsInputBlocked(true);

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        openingRoutine = StartCoroutine(SpawnNextFrame());
    }

    private IEnumerator SpawnNextFrame()
    {
        // Do not pass the opening confirmation input to a newly enabled save slot.
        yield return null;

        savesInstance = Instantiate(savesPrefab);
        savesInstance.name = savesPrefab.name;

        //RectTransform root = savesInstance.GetComponent<RectTransform>();
        //root.localScale = Vector3.one;
        //root.localRotation = Quaternion.identity;

        //Canvas canvas = savesInstance.GetComponent<Canvas>();
        //canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        //canvas.worldCamera = null;

        SettingsReturnButton oldReturn = savesInstance.GetComponentInChildren<SettingsReturnButton>(true);
        Button returnButton = oldReturn != null ? oldReturn.GetComponentInParent<Button>() : null;
        if (returnButton != null)
        {
            // The source canvas has a large Z offset that clips the button in overlay mode.
            RectTransform buttonRect = returnButton.GetComponent<RectTransform>();
            Vector3 position = buttonRect.localPosition;
            position.z = 0f;
            buttonRect.localPosition = position;
            returnButton.onClick.AddListener(CloseSaves);
        }
        else
            Debug.LogWarning("Saves panel has no return button; use Escape or gamepad cancel to close it.", savesInstance);

        openingRoutine = null;
    }

    private void Update()
    {
        if (!isOpen || SaveNamePopup.BlocksMenuInput)
            return;

        bool escapePressed = closeWithEscape && Input.GetKeyDown(KeyCode.Escape);
        bool cancelPressed = Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame;

        if (escapePressed || cancelPressed)
            CloseSaves();
    }

    public void CloseSaves()
    {
        if (!isOpen || SaveNamePopup.BlocksMenuInput)
            return;

        CloseInternal();
    }

    public void ToggleSaves()
    {
        if (isOpen)
            CloseSaves();
        else
            OpenSaves();
    }

    private void OnDisable()
    {
        CloseInternal();
    }

    private void CloseInternal()
    {
        if (!isOpen)
            return;

        if (openingRoutine != null)
        {
            StopCoroutine(openingRoutine);
            openingRoutine = null;
        }

        if (savesInstance != null)
        {
            savesInstance.SetActive(false);
            Destroy(savesInstance);
            savesInstance = null;
        }

        isOpen = false;

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            if (startMenuManager != null)
                startMenuManager.SetSettingsInputBlocked(false);
        }
    }
}
