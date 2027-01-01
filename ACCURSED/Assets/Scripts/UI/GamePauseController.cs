using UnityEngine;

public class GamePauseController : MonoBehaviour
{
    // This class manages globally Pausing/Resuming 
    public static GamePauseController Instance { get; private set; }

    private bool isPaused;
    void Awake()
    {
        isPaused = false;

        // Singleton check
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public bool CheckIfPaused()
    {
        return isPaused || (GlobalUIController.Coordinated && GlobalUIController.Instance.HasPause);
    }

    public void PauseGame()
    {
        isPaused = true;
        if (GlobalUIController.Coordinated)
            GlobalUIController.Instance.SetGamePaused(true);
        else
            Time.timeScale = 0f;
    }

    public void ResumeGame()
    {
        isPaused = false;
        if (GlobalUIController.Coordinated)
            GlobalUIController.Instance.SetGamePaused(false);
        else
            Time.timeScale = 1f;
    }

    void Update()
    {
        
    }

    private void FixedUpdate()
    {
        
    }
}
