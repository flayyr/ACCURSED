using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class Inventory_ItemSlot : MonoBehaviour, IPointerClickHandler
{

    [SerializeField] public GameObject itemSlot;
    [SerializeField] public GameObject itemSprDisplay;
    [SerializeField] public GameObject itemBox;
    //[SerializeField] public GameObject infoPanel;
    [SerializeField] public GameObject quantityText;
    [SerializeField] public GameObject selectedHue;

    private bool isEmpty;
    ButtonHighlight highlight;
    private int quantity;

    public static GameObject selectedSlot;
    public static GameObject rightClickOptions;
    [Header("UI")]
    [SerializeField] private Image itemIcon;

    [SerializeField] private ItemInfoPanel infoPanel;
    private InventoryStack stack;
    private PlayerInventory inventory;

    public InventoryStack BoundStack => stack;
    public PlayerInventory BoundInventory => inventory;
    public ItemPickupSO BoundItem => stack != null ? stack.item : null;

    public Button b;

    void Awake()
    {
        b = GetComponent<Button>();
        b.onClick.AddListener(ExecuteTask);

        highlight = itemSlot.GetComponent<ButtonHighlight>();

        selectedHue.SetActive(false);
        selectedSlot = null;
    }

    // Executes when the ItemSlot is left-clicked, updates the Info Panel
    void ExecuteTask()
    {
        if (isEmpty)
            return;

        if (stack == null || stack.item == null)
            return;

        SetSelected();

        ItemInfoPanel targetInfoPanel = infoPanel != null
            ? infoPanel
            : ItemInfoPanel.Instance;

        if (targetInfoPanel != null)
        {
            int totalHeld = inventory != null
                ? inventory.GetQuantity(stack.item.itemID)
                : stack.quantity;

            targetInfoPanel.Display(stack.item, totalHeld);
        }
    }

    // Makes sure the selected item 
    void UpdateActivity()
    {
        if (isEmpty)
        {
            quantityText.SetActive(false);
            highlight.isEnabled = false;
        }
        else
        {
            quantityText.SetActive(true);
            highlight.isEnabled = true;
        }

        if (quantityText != null)
        {
            quantityText.SetActive(!isEmpty);
        }

        if (highlight != null)
        {
            highlight.isEnabled = !isEmpty;
        }
    }

    // Update is called once per frame
    void Update()
    {
        UpdateActivity();
        ManageSelectionProperties();
    }

    public bool CheckIfEmpty()
    {
        return isEmpty;
    }

    public void SetIfEmpty(bool b)
    {
        this.isEmpty = b;
    }

    public void SetQuantity(int quantity)
    {
        quantityText.GetComponent<TextMeshProUGUI>().text = quantity.ToString();
        this.quantity = quantity;
    }

    public bool CheckIfSelected()
    {
        if (itemSlot == null)
            return false;

        return itemSlot.Equals(selectedSlot);
    }

    public void SetSelected()
    {
        //selectedSlot = itemSlot;

        if (itemSlot != null)
        {
            selectedSlot = itemSlot;
        }
        else
        {
            selectedSlot = gameObject;
        }
    }

    public void ManageSelectionProperties()
    {
        if (selectedHue == null)
            return;

        if (CheckIfSelected())
        {
            selectedHue.SetActive(true);
        }
        else
        {
            selectedHue.SetActive(false);
        }
    }
    

    public void Bind(InventoryStack newStack, PlayerInventory newInventory, ItemInfoPanel infoPanelOverride = null)
    {
        stack = newStack;
        inventory = newInventory;

        if (infoPanelOverride != null)
            infoPanel = infoPanelOverride;

        isEmpty = stack == null || stack.item == null;

        RefreshVisual();
        UpdateActivity();
    }

    private void RefreshVisual()
    {
        if (isEmpty)
        {
            ClearVisual();
            return;
        }

        ItemPickupSO item = stack.item;

        if (itemSprDisplay != null)
        {
            Image itemImage = itemSprDisplay.GetComponent<Image>();

            if (itemImage != null)
            {
                itemImage.sprite = item.itemSpr;
                itemImage.color = item.itemSpr != null
                    ? Color.white
                    : new Color(0f, 0f, 0f, 0f);
            }
        }

        if (itemBox != null)
        {
            Image boxImage = itemBox.GetComponent<Image>();

            if (boxImage != null)
                boxImage.color = new Color32(30, 30, 30, 255);
        }

        if (quantityText != null)
        {
            TMP_Text text = quantityText.GetComponent<TMP_Text>();

            if (text != null)
            {
                text.text = stack.quantity.ToString();
            }
        }
    }

    private void ClearVisual()
    {
        if (itemSprDisplay != null)
        {
            Image itemImage = itemSprDisplay.GetComponent<Image>();

            if (itemImage != null)
            {
                itemImage.sprite = null;
                itemImage.color = new Color(0f, 0f, 0f, 0f);
            }
        }

        if (itemBox != null)
        {
            Image boxImage = itemBox.GetComponent<Image>();

            if (boxImage != null)
                boxImage.color = Color.black;
        }

        if (quantityText != null)
        {
            TMP_Text text = quantityText.GetComponent<TMP_Text>();

            if (text != null)
                text.text = "";
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (isEmpty)
            return;

        if (stack == null || stack.item == null)
            return;

        if (GlobalUIController.Coordinated && eventData.button == PointerEventData.InputButton.Left &&
            StatusEquipmentSelection.Instance != null && StatusEquipmentSelection.Instance.IsSelecting)
        {
            StatusEquipmentSelection.Instance.OnInventorySlotClicked(this);
            return;
        }

        if (eventData.button != PointerEventData.InputButton.Right)
            return;

        SetSelected();

        if (RightClickOptions.Instance != null)
        {
            RightClickOptions.Instance.Open(this);
        }
        else
        {
            Debug.LogError("RightClickOptions.Instance is NULL.");
        }
    }
}