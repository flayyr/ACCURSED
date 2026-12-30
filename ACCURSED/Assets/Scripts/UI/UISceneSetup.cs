using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

// Adjusts the scene for UITemplate_New before other UI elements start working.
// Runs after the PersistentPlayer and before the UI scripts that depend on these adjustments.
[DefaultExecutionOrder(-90)]
[DisallowMultipleComponent]
public class UISceneSetup : MonoBehaviour
{
    [Header("Template references (assigned on the prefab)")]
    [SerializeField] private ItemManager itemManagerPrefab;
    [SerializeField] private EventSystem eventSystem;

    [Header("Optional scene overrides (leave empty to find automatically)")]
    [SerializeField] private PersistentPlayer playerOverride;
    [SerializeField] private Camera cameraOverride;

    public PersistentPlayer Player { get; private set; }
    public Camera SceneCamera { get; private set; }

    private void Awake()
    {
        EnsureItemManager();
        EnsureSingleEventSystem();
        BindPlayer();
        BindCamera();
    }

    private void Start()
    {
        EnsureSingleEventSystem();
        if (Player == null) BindPlayer();
        if (SceneCamera == null) BindCamera();
        Validate();
    }

    private void EnsureItemManager()
    {
        if (ItemManager.Instance != null || FindFirstObjectByType<ItemManager>() != null)
            return;

        if (itemManagerPrefab != null)
            Instantiate(itemManagerPrefab).name = itemManagerPrefab.name;
    }

    private void EnsureSingleEventSystem()
    {
        List<EventSystem> active = FindActiveEventSystems();

        if (active.Count == 0)
        {
            if (eventSystem == null)
                return;

            eventSystem.gameObject.SetActive(true);
            eventSystem.enabled = true;
            SetInputModulesEnabled(eventSystem, true);
            Debug.LogWarning("UISceneSetup: No active EventSystem. Enabled the template's EventSystem.", this);
            return;
        }

        EventSystem keep = active.Contains(eventSystem) ? eventSystem : active[0];

        foreach (EventSystem other in active)
        {
            if (other == keep)
                continue;

            Debug.LogWarning("UISceneSetup: Disabled extra EventSystem '" + other.name + "'. Keeping '" + keep.name + "'.", other);
            SetInputModulesEnabled(other, false);
            other.enabled = false;
        }
    }

    private static List<EventSystem> FindActiveEventSystems()
    {
        List<EventSystem> active = new List<EventSystem>();

        foreach (EventSystem found in FindObjectsByType<EventSystem>(FindObjectsSortMode.None))
        {
            if (found.enabled && found.gameObject.activeInHierarchy)
                active.Add(found);
        }

        return active;
    }

    private static void SetInputModulesEnabled(EventSystem system, bool value)
    {
        foreach (BaseInputModule module in system.GetComponents<BaseInputModule>())
            module.enabled = value;
    }

    private void BindPlayer()
    {
        Player = PersistentPlayer.Instance != null ? PersistentPlayer.Instance : playerOverride;

        if (Player == null)
            return;

        if (Player.GetComponent<StatusEquipmentManager>() == null)
            Player.gameObject.AddComponent<StatusEquipmentManager>();
    }

    private void BindCamera()
    {
        SceneCamera = cameraOverride != null ? cameraOverride : Camera.main;

        if (SceneCamera == null)
            return;

        foreach (CanvasViewportLocker locker in GetComponentsInChildren<CanvasViewportLocker>(true))
        {
            if (locker.targetCamera != null && cameraOverride == null)
                continue;

            locker.targetCamera = SceneCamera;

            locker.GetComponent<Canvas>().worldCamera = SceneCamera;
        }
    }

    private void Validate()
    {
        if (itemManagerPrefab == null)
            Report("Item Manager Prefab is not assigned.");

        if (eventSystem == null)
            Report("Event System is not assigned.");

        if (ItemManager.Instance == null)
            Report("No ItemManager is available.");

        if (SceneCamera == null)
            Report("No camera found. Tag the scene camera MainCamera or assign Camera Override.");

        int eventSystems = FindActiveEventSystems().Count;
        if (eventSystems != 1)
            Report("Expected exactly one EventSystem, found " + eventSystems + ".");

        if (Player == null)
        {
            Report("No player found. Add the Player prefab or assign Player Override.");
            return;
        }

        Require<PlayerData>();
        Require<PlayerInventory>();
        Require<StatusEquipmentManager>();
        Require<StatusSkillEquipment>();
    }

    private void Require<T>() where T : Component
    {
        if (Player.GetComponent<T>() == null)
            Report("Player '" + Player.name + "' is missing " + typeof(T).Name + ".");
    }

    private void Report(string problem)
    {
        Debug.LogError("UISceneSetup (" + gameObject.scene.name + "): " + problem, this);
    }
}
