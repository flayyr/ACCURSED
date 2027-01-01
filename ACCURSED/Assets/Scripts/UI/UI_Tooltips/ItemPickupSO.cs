using UnityEngine;

public enum ItemCategory
{
    Vestiges,
    Remembrances,
    Fables,
    Soulbinds,
    Keepsakes,
    Consumables,
    Upgrades,
    Key
}

[CreateAssetMenu(fileName = "NewItem", menuName = "Items/Item Pickup")]
public class ItemPickupSO : ScriptableObject
{
    [Header("Identity")]
    [Tooltip("Stable identity shared by every copy of this item. Do not change it after the item is in use.")]
    public string itemID;

    [Header("Display")]
    public string itemName;
    public Sprite itemSpr;

    [TextArea(2, 5)] public string itemDesc;

    [Header("Pickup presentation")]
    public bool isSpecialItem;
    public bool isImportantItem;

    [Header("Inventory")]
    public ItemCategory itemCategory;

    public bool canUse;

    [Min(1)] public int maxStackSize = 10;
}