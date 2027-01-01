using UnityEngine;
using System.Collections.Generic;

public class SpecialItemPickup : ItemPickup
{
    [SerializeField] GameObject UIPromptPrefab;
    [SerializeField] GameObject UISpecialItemPickup;
    [SerializeField] private Transform container;

    public Queue<ItemPickupSO> itemPickupQueue;
    bool addedNewObjectThisUpdate = false;
    private int addedFrame = -1;

    private ItemPickupSO specialItem;
    private GameObject itemShowcase;
    public bool HasItem => specialItem != null;
    private PlayerControllerNew playerController;
    void Awake()
    {

    }

    public void Update()
    {
        if (GlobalUIController.Coordinated && playerController == null &&
            PersistentPlayer.Instance != null &&
            PersistentPlayer.Instance.TryGetComponent(out playerController))
            playerController.InteractKeyPressed += OnInteractPressed;

        if (!GlobalUIController.Coordinated && specialItem != null && Input.GetKeyDown(KeyCode.E) && !addedNewObjectThisUpdate)
        {
            ConfirmItem();
        }

        //keep this at the bottom of update, it stops the new object from getting deleted the same frame it's added
        if (addedNewObjectThisUpdate)
        {
            addedNewObjectThisUpdate = false;
        }
    }

    private void OnInteractPressed()
    {
        if (GlobalUIController.Coordinated && specialItem != null && Time.frameCount != addedFrame)
            ConfirmItem();
    }

    private void OnDisable()
    {
        if (playerController != null)
            playerController.InteractKeyPressed -= OnInteractPressed;
        playerController = null;
    }

    public override void AddItem(ItemPickupSO item)
    {
        GetComponent<ToolTipManager>().Prompt("OK");

        // instantiate normal item showcase
        itemShowcase = Instantiate(UISpecialItemPickup, container, false);
        
        addedNewObjectThisUpdate = true;
        addedFrame = Time.frameCount;
        
        itemShowcase.GetComponent<SpecialItemPickupUI>().Initialize(item);

        // assign to item
        specialItem = item;
        GetComponent<ToolTipManager>().BeginPickupConfirmation();
    }

    public override void ConfirmItem()
    {
        // pseudocode: add item to inventory
        
        Destroy(itemShowcase);
        itemShowcase = null;
        specialItem = null;
        GetComponent<ToolTipManager>().EndPickupConfirmationIfEmpty();

    }
}
