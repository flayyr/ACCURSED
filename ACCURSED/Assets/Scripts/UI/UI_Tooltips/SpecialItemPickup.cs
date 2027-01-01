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
        GameObject itemShowcase = Instantiate(UISpecialItemPickup, container, false);
        NormalItemPickupUI normalItemShowcaseProperties = itemShowcase.GetComponent<NormalItemPickupUI>(); // this line might be useless but keeping here for security
        
        addedNewObjectThisUpdate = true;
        addedFrame = Time.frameCount;
        
        itemShowcase.GetComponent<SpecialItemPickupUI>().Initialize(item);

        // assign to item
        specialItem = item;
        specialItem.itemShowcaseUIObj = itemShowcase;
        GetComponent<ToolTipManager>().BeginPickupConfirmation();
    }

    public override void ConfirmItem()
    {
        // pseudocode: add item to inventory
        
        Destroy(specialItem.itemShowcaseUIObj);
        specialItem = null;
        GetComponent<ToolTipManager>().EndPickupConfirmationIfEmpty();

    }
}
