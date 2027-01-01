using UnityEngine;
using System.Collections;

public class TravelMenuController : MonoBehaviour
{
    public static TravelMenuController Instance { get; private set; }

    [SerializeField] private GameObject travelMenu;
    [SerializeField] private CanvasGroup menuCanvas;

    private bool isOpen = false;
    public static bool EscPressedThisFrame = false;

    private Coroutine menuAppear;

    public static MajorRegion currentRegion;

    void Awake()
    {
        travelMenu.SetActive(false);

        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        //CHANGE THIS
        //currentRegion = "The Altar";

    }

    void Update()
    {
        if (GlobalUIController.Coordinated)
            return;

        if (isOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            EscPressedThisFrame = true;
            isOpen = false;
            CloseMenu();
        }
        else if (Input.GetKeyDown(KeyCode.Escape) && EscPressedThisFrame)
        {
            EscPressedThisFrame = false;
        }
    }

    public void OpenMenu()
    {
        StopCurrentTransition();
        travelMenu.SetActive(true);
        isOpen = true;

        menuAppear = StartCoroutine(MenuOpenRoutine());
        if (GlobalUIController.Coordinated)
            GlobalUIController.Instance.Open(this, CloseMenu, true, false, travelMenu);
        //PersistentPlayer.controllerInstance.SetState(PlayerControlState.Disabled);
    }

    public void CloseMenu()
    {
        StopCurrentTransition();
        isOpen = false;

        menuAppear = StartCoroutine(MenuCloseRoutine());
        if (GlobalUIController.Coordinated)
            GlobalUIController.Instance.Close(this);
        //PersistentPlayer.controllerInstance.SetState(PlayerControlState.Normal);
    }

    private IEnumerator MenuOpenRoutine()
    {

        menuCanvas.alpha = 0f;
        yield return UITransitions.Instance.FadeTransition(menuCanvas, 0f, 1f, 0.1f);
    }

    private IEnumerator MenuCloseRoutine()
    {
        menuCanvas.alpha = 1f;
        yield return UITransitions.Instance.FadeTransition(menuCanvas, 1f, 0f, 0.1f);
        travelMenu.SetActive(false);
    }

    public void OpenTravel()
    {

    }

    public bool getIsOpen()
    {
        return isOpen;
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
