using UnityEngine;
using System.Collections;

public class InventoryController : MonoBehaviour

{
    public static InventoryController Instance { get; private set; }

    [SerializeField] public GameObject ui;
    [SerializeField] public CanvasGroup inventoryCG;

    private bool isOpen;
    public static bool EscPressedThisFrame = false;
    private Coroutine menuAppear;
    private bool returnToEscMenu;

    void Awake()
    {
        isOpen = false;

        // Singleton check
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        ui.SetActive(false);
    }

    void Update()
    {
        if (GlobalUIController.Coordinated)
            return;

        EscPressedThisFrame = false;
        if (isOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            EscPressedThisFrame = true;
            if (RightClickOptions.Instance != null && RightClickOptions.Instance.GetIsOpen())
                RightClickOptions.Instance.Close();
            else
                CloseInventory();
        }
    }

    public void OpenInventory()
    {
        if (GlobalUIController.Coordinated && !isOpen)
        {
            returnToEscMenu = EscMenuController.Instance != null &&
                EscMenuController.Instance.getIsOpen() &&
                (StatusEquipmentSelection.Instance == null || !StatusEquipmentSelection.Instance.IsSelecting);
            GlobalUIController.Instance.Open(this, HandleBack, true, false, ui);
        }
        StopCurrentTransition();
        ui.SetActive(true);
        isOpen = true;

        menuAppear = StartCoroutine(InventoryOpenRoutine());
    }

    public void CloseInventory()
    {
        if (GlobalUIController.Coordinated)
        {
            if (returnToEscMenu && GlobalUIController.Instance.HasFocus(this) &&
                EscMenuController.Instance != null)
                EscMenuController.Instance.OpenMenu();
            GlobalUIController.Instance.Close(this);
            returnToEscMenu = false;
        }
        StopCurrentTransition();
        isOpen = false;

        menuAppear = StartCoroutine(InventoryCloseRoutine());
    }

    private IEnumerator InventoryOpenRoutine()
    {

        inventoryCG.alpha = 0f;
        yield return UITransitions.Instance.FadeTransition(inventoryCG, 0f, 1f, 0.1f);
    }

    private IEnumerator InventoryCloseRoutine()
    {
        inventoryCG.alpha = 1f;
        yield return UITransitions.Instance.FadeTransition(inventoryCG, 1f, 0f, 0.1f);
        ui.SetActive(false);
    }

    public bool getIsOpen()
    {
        return isOpen;
    }

    private void HandleBack()
    {
        if (RightClickOptions.Instance != null && RightClickOptions.Instance.GetIsOpen())
            RightClickOptions.Instance.Close();
        else
            CloseInventory();
    }

    private void OnDestroy()
    {
        if (GlobalUIController.Coordinated)
            GlobalUIController.Instance.Close(this);
        if (Instance == this)
            Instance = null;
    }

    private void StopCurrentTransition()
    {
        if (menuAppear != null)
        {
            StopCoroutine(menuAppear);
            menuAppear = null;
        }
    }

}
