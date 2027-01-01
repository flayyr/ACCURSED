#if UNITY_INCLUDE_TESTS
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ItemIdentityTests
{
    [Test]
    public void SceneIdsKeepExistingAndRepairMissingOrDuplicate()
    {
        Scene scene = EditorSceneManager.NewPreviewScene();
        try
        {
            WorldItemPickup first = CreatePickup(scene, "first", "existing");
            WorldItemPickup second = CreatePickup(scene, "second", "existing");
            WorldItemPickup third = CreatePickup(scene, "third", "");

            typeof(ItemIdentityValidation).GetMethod("AssignSceneIds", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { scene, "" });

            Assert.AreEqual("existing", first.WorldPickupID);
            Assert.IsNotEmpty(second.WorldPickupID);
            Assert.IsNotEmpty(third.WorldPickupID);
            Assert.AreNotEqual(first.WorldPickupID, second.WorldPickupID);
            Assert.AreNotEqual(second.WorldPickupID, third.WorldPickupID);
            string secondId = second.WorldPickupID;
            typeof(ItemIdentityValidation).GetMethod("AssignSceneIds", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { scene, "" });
            Assert.AreEqual(secondId, second.WorldPickupID);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    [Test]
    public void InvalidSkillAndMissingFieldsAreReported()
    {
        SkillItemSO skill = ScriptableObject.CreateInstance<SkillItemSO>();
        try
        {
            skill.itemID = "";
            skill.itemName = "";
            string[] problems = ItemIdentityValidation.ItemProblems(skill).ToArray();
            Assert.IsTrue(problems.Any(p => p.Contains("Item ID")));
            Assert.IsTrue(problems.Any(p => p.Contains("Item name")));
            Assert.IsTrue(problems.Any(p => p.Contains("sprite")));
            Assert.IsTrue(problems.Any(p => p.Contains("Skill ability")));
        }
        finally
        {
            Object.DestroyImmediate(skill);
        }
    }

    [Test]
    public void DuplicateDefinitionIdsAreReported()
    {
        string firstPath = AssetDatabase.GenerateUniqueAssetPath("Assets/Editor/ItemIdentityTestA.asset");
        string secondPath = AssetDatabase.GenerateUniqueAssetPath("Assets/Editor/ItemIdentityTestB.asset");
        ItemPickupSO first = ScriptableObject.CreateInstance<ItemPickupSO>();
        ItemPickupSO second = ScriptableObject.CreateInstance<ItemPickupSO>();
        try
        {
            first.itemID = second.itemID = System.Guid.NewGuid().ToString("N");
            AssetDatabase.CreateAsset(first, firstPath);
            AssetDatabase.CreateAsset(second, secondPath);
            Assert.IsTrue(ItemIdentityValidation.ItemProblems(first).Any(p => p.Contains(secondPath)));
        }
        finally
        {
            if (!AssetDatabase.DeleteAsset(firstPath))
                Object.DestroyImmediate(first);
            if (!AssetDatabase.DeleteAsset(secondPath))
                Object.DestroyImmediate(second);
        }
    }

    [Test]
    public void MigratedItemRetainsItsDisplayData()
    {
        ItemPickupSO item = AssetDatabase.LoadAssetAtPath<ItemPickupSO>("Assets/Scripts/UI/UI_Inventory/Items/TestItem.asset");
        Assert.IsNotNull(item);
        Assert.AreEqual("test-item", item.itemID);
        Assert.AreEqual("Test Item", item.itemName);
        Assert.AreEqual("This is a test item", item.itemDesc);
        Assert.IsNotNull(item.itemSpr);
        Assert.AreEqual(ItemCategory.Consumables, item.itemCategory);
        Assert.AreEqual(10, item.maxStackSize);
    }

    [Test]
    public void NewTemplateUsesTheMigratedInventoryComponents()
    {
        GameObject template = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/UITemplate_New.prefab");
        Assert.IsNotNull(template);
        Assert.IsNotNull(template.GetComponentInChildren<ItemInfoPanel>(true));
        Assert.IsNotNull(template.GetComponentInChildren<InventoryStorageManager>(true));
    }

    [Test]
    public void ListNotificationsCountDefinitionsWithoutCreatingCopies()
    {
        GameObject owner = new GameObject("tooltip test");
        ItemPickupSO first = ScriptableObject.CreateInstance<ItemPickupSO>();
        ItemPickupSO second = ScriptableObject.CreateInstance<ItemPickupSO>();
        try
        {
            first.itemID = "first";
            second.itemID = "second";
            first.itemName = second.itemName = "same name";
            ToolTipManager tooltip = owner.AddComponent<ToolTipManager>();
            var stack = (Dictionary<string, StackedItem>)typeof(ToolTipManager)
                .GetMethod("StackItems", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(tooltip, new object[] { new List<ItemPickupSO> { first, first, second } });

            Assert.AreEqual(2, stack.Count);
            Assert.AreSame(first, stack["first"].item);
            Assert.AreEqual(2, stack["first"].quantity);
            Assert.AreSame(second, stack["second"].item);
            Assert.AreEqual(1, stack["second"].quantity);
        }
        finally
        {
            Object.DestroyImmediate(owner);
            Object.DestroyImmediate(first);
            Object.DestroyImmediate(second);
        }
    }

    [Test]
    public void PickupsAwardTheirOwnQuantitiesAndRejectDuplicateIds()
    {
        GameObject managerObject = new GameObject("item manager");
        GameObject player = new GameObject("item test player");
        GameObject firstObject = new GameObject("first pickup");
        GameObject secondObject = new GameObject("second pickup");
        GameObject duplicateObject = new GameObject("duplicate pickup");
        ItemPickupSO item = ScriptableObject.CreateInstance<ItemPickupSO>();
        try
        {
            player.tag = "Player";
            PlayerInventory inventory = player.AddComponent<PlayerInventory>();
            ItemManager manager = managerObject.AddComponent<ItemManager>();
            item.itemID = "test-quantity";
            item.itemName = "Test";
            WorldItemPickup first = ConfigurePickup(firstObject, item, "first-id", 2);
            WorldItemPickup second = ConfigurePickup(secondObject, item, "second-id", 5);
            WorldItemPickup duplicate = ConfigurePickup(duplicateObject, item, "first-id", 1);

            Assert.IsTrue(manager.RegisterWorldItem(first));
            LogAssert.Expect(LogType.Error, "Duplicate world pickup ID found!first pickupduplicate pickupID: first-id");
            Assert.IsFalse(manager.RegisterWorldItem(duplicate));
            LogAssert.Expect(LogType.Error, "duplicate pickup is not registered with a unique World Pickup ID.");
            Assert.IsFalse(manager.CollectWorldItem(duplicate));
            Assert.IsTrue(manager.RegisterWorldItem(second));
            Assert.IsTrue(manager.CollectWorldItem(first));
            Assert.IsTrue(manager.CollectWorldItem(second));
            Assert.AreEqual(7, inventory.GetQuantity(item.itemID));
            Assert.AreEqual(2, manager.CollectedItems[0].quantity);
            Assert.AreEqual(5, manager.CollectedItems[1].quantity);
        }
        finally
        {
            Object.DestroyImmediate(duplicateObject);
            Object.DestroyImmediate(secondObject);
            Object.DestroyImmediate(firstObject);
            Object.DestroyImmediate(player);
            Object.DestroyImmediate(managerObject);
            Object.DestroyImmediate(item);
        }
    }

    [Test]
    public void MigratedVitaScenesHaveDistinctIdsAndPreservedFragmentQuantity()
    {
        string[] paths =
        {
            "Assets/Scenes/_Game/2. Vita/Vita.unity",
            "Assets/Scenes/_Game/2. Vita/VitaCliff.unity",
            "Assets/Scenes/_Game/2. Vita/VitaSouth.unity"
        };
        HashSet<string> ids = new HashSet<string>();
        Dictionary<string, ItemPickupSO> itemIds = new Dictionary<string, ItemPickupSO>();
        bool foundFragment = false;
        foreach (string path in paths)
        {
            Scene scene = EditorSceneManager.OpenPreviewScene(path);
            try
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (WorldItemPickup pickup in root.GetComponentsInChildren<WorldItemPickup>(true))
                    {
                        Assert.IsFalse(string.IsNullOrWhiteSpace(pickup.WorldPickupID), path + " / " + pickup.name);
                        Assert.IsTrue(ids.Add(pickup.WorldPickupID), path + " / " + pickup.name);
                        Assert.Greater(pickup.Quantity, 0, path + " / " + pickup.name);
                        if (pickup.Item != null && !string.IsNullOrWhiteSpace(pickup.Item.itemID))
                        {
                            if (itemIds.TryGetValue(pickup.Item.itemID, out ItemPickupSO existingItem))
                                Assert.AreSame(existingItem, pickup.Item, path + " / " + pickup.name);
                            else
                                itemIds.Add(pickup.Item.itemID, pickup.Item);
                        }
                        if (pickup.WorldPickupID == "stone3")
                        {
                            Assert.AreEqual("Vei1", pickup.Item.itemID);
                            Assert.AreEqual(5, pickup.Quantity);
                            foundFragment = true;
                        }
                    }
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
        Assert.IsTrue(foundFragment);
    }

    private static WorldItemPickup ConfigurePickup(GameObject gameObject, ItemPickupSO item, string id, int quantity)
    {
        WorldItemPickup pickup = gameObject.AddComponent<WorldItemPickup>();
        SerializedObject serialized = new SerializedObject(pickup);
        serialized.FindProperty("item").objectReferenceValue = item;
        serialized.FindProperty("worldPickupID").stringValue = id;
        serialized.FindProperty("quantity").intValue = quantity;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return pickup;
    }

    private static WorldItemPickup CreatePickup(Scene scene, string name, string id)
    {
        GameObject gameObject = new GameObject(name);
        SceneManager.MoveGameObjectToScene(gameObject, scene);
        WorldItemPickup pickup = gameObject.AddComponent<WorldItemPickup>();
        SerializedObject serialized = new SerializedObject(pickup);
        serialized.FindProperty("worldPickupID").stringValue = id;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return pickup;
    }
}
#endif
