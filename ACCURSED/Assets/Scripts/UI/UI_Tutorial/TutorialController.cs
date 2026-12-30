using UnityEngine;

public class TutorialController : MonoBehaviour

{
    public static TutorialController Instance { get; private set; }

    [SerializeField] public GameObject ui;

    [SerializeField] public TutorialSO debugPopup; //debug

    private bool isOpen;
    public static bool EscPressedThisFrame = false;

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
        //CheckIfClosed();
        DebugCommand(); //debug

        if (GlobalUIController.Coordinated)
            return;

        if (isOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            HideTutorial();
            EscPressedThisFrame = true;
        }
        else if (Input.GetKeyDown(KeyCode.Escape) && EscPressedThisFrame)
        {
            EscPressedThisFrame = false;
        }
    }

    public void ShowTutorial(TutorialSO popup)
    {
        //currentTutUI = Instantiate(ui);
        //currentTutUI.GetComponent<TutorialUI>().Initialize(popup);

        ui.SetActive(true);
        ui.GetComponent<TutorialUI>().Initialize(popup);
        

        isOpen = true;
        if (GlobalUIController.Coordinated)
            GlobalUIController.Instance.Open(this, HideTutorial, true, true, ui);
        else
            GamePauseController.Instance.PauseGame();
    }

    public void HideTutorial()
    {
        //Destroy(currentTutUI);

        ui.SetActive(false);

        isOpen = false;
        if (GlobalUIController.Coordinated)
            GlobalUIController.Instance.Close(this);
        else
            GamePauseController.Instance.ResumeGame();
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

    void DebugCommand() // press T for debug tutorial
    {
        if (Input.GetKeyDown(KeyCode.T) && !isOpen)
        {
            TutorialController.Instance.ShowTutorial(debugPopup);
        }

     
    }
}
