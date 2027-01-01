using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class ItemInfoPanel : MonoBehaviour
{
    public static ItemInfoPanel Instance { get; private set; }

    [SerializeField] public GameObject itemName;
    [SerializeField] public GameObject itemType;
    [SerializeField] public GameObject labelingText;
    [SerializeField] public GameObject numberHeld;
    [SerializeField] public GameObject itemDesc;

    [SerializeField] private Image itemDisplay;

    private void Awake()
    {

        // Singleton check
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        //Debug.Log("MY NAME IS INFO PANEL AND I EXIST");

        ClearDisplay();

    }
    private void ClearDisplay()
    {
        if (labelingText != null)
            labelingText.SetActive(false);

        SetText(itemName, "");
        SetText(itemType, "");
        SetText(numberHeld, "");
        SetText(itemDesc, "");
        if (itemDisplay != null)
            itemDisplay.enabled = false;
    }

    public void Display(ItemPickupSO item, int totalHeld)
    {
        if (item == null)
            return;

        if (labelingText != null)
            labelingText.SetActive(true);

        SetText(itemName, item.itemName);

        SetText(itemType, item.itemCategory.ToString());

        SetText(labelingText, "No. Held: " + totalHeld);

        SetText(itemDesc, item.itemDesc);

        if (itemDisplay != null)
        {
            itemDisplay.sprite = item.itemSpr;
            itemDisplay.enabled = item.itemSpr != null;
        }
    }

    private void SetText(GameObject target, string value)
    {
        if (target == null)
            return;

        TMP_Text text = target.GetComponent<TMP_Text>();

        if (text != null)
            text.text = value;
    }
}
