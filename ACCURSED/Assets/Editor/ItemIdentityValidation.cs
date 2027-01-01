using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[CustomEditor(typeof(ItemPickupSO), true)]
public class ItemPickupSOInspector : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        ItemPickupSO item = (ItemPickupSO)target;
        foreach (string problem in ItemIdentityValidation.ItemProblems(item))
            EditorGUILayout.HelpBox(problem, MessageType.Warning);

        if (GUILayout.Button("Generate New Item ID") &&
            (string.IsNullOrWhiteSpace(item.itemID) ||
             EditorUtility.DisplayDialog("Change item ID?",
                 "Changing an existing item ID can break inventory and equipment references. Continue?",
                 "Change ID", "Cancel")))
        {
            Undo.RecordObject(item, "Generate item ID");
            item.itemID = Guid.NewGuid().ToString("N");
            EditorUtility.SetDirty(item);
        }
    }
}

[InitializeOnLoad]
public class ItemIdentityValidation : IPreprocessBuildWithReport, IProcessSceneWithReport
{
    private static readonly Dictionary<string, string> buildWorldIds = new Dictionary<string, string>();
    private static readonly Dictionary<string, ItemPickupSO> buildItemIds = new Dictionary<string, ItemPickupSO>();
    private static readonly HashSet<ItemPickupSO> buildValidatedItems = new HashSet<ItemPickupSO>();
    public int callbackOrder => 0;

    static ItemIdentityValidation()
    {
        EditorSceneManager.sceneSaving += AssignSceneIds;
    }

    public static IEnumerable<string> ItemProblems(ItemPickupSO item)
    {
        if (string.IsNullOrWhiteSpace(item.itemID))
            yield return "Item ID is required.";
        else
        {
            foreach (string guid in AssetDatabase.FindAssets("t:ItemPickupSO"))
            {
                ItemPickupSO other = AssetDatabase.LoadAssetAtPath<ItemPickupSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (other != null && other != item && other.itemID == item.itemID)
                    yield return "Item ID is also used by " + AssetDatabase.GetAssetPath(other) + ".";
            }
        }

        if (string.IsNullOrWhiteSpace(item.itemName))
            yield return "Item name is required.";
        if (item.itemSpr == null)
            yield return "Item sprite is required.";
        if (item.maxStackSize < 1)
            yield return "Maximum stack size must be at least one.";
        if (item is SkillItemSO skill && !skill.IsValid)
            yield return "Skill ability is missing or does not match the skill category.";
    }

    [MenuItem("Tools/Items/Validate Item Definitions")]
    public static void ValidateItemDefinitions()
    {
        int problems = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:ItemPickupSO"))
        {
            ItemPickupSO item = AssetDatabase.LoadAssetAtPath<ItemPickupSO>(AssetDatabase.GUIDToAssetPath(guid));
            if (item == null)
                continue;
            foreach (string problem in ItemProblems(item))
            {
                Debug.LogWarning(item.name + ": " + problem, item);
                problems++;
            }
        }
        Debug.Log("Item validation finished: " + problems + " issue(s).");
    }

    private static void AssignSceneIds(Scene scene, string path)
    {
        HashSet<string> ids = new HashSet<string>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (WorldItemPickup pickup in root.GetComponentsInChildren<WorldItemPickup>(true))
            {
                SerializedObject serialized = new SerializedObject(pickup);
                SerializedProperty id = serialized.FindProperty("worldPickupID");
                if (!string.IsNullOrWhiteSpace(id.stringValue) && ids.Add(id.stringValue))
                    continue;

                id.stringValue = Guid.NewGuid().ToString("N");
                ids.Add(id.stringValue);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(pickup);
                Debug.Log("Assigned world pickup ID to " + pickup.name + " in " + scene.path + ".", pickup);
            }
        }
    }

    public void OnPreprocessBuild(BuildReport report)
    {
        buildWorldIds.Clear();
        buildItemIds.Clear();
        buildValidatedItems.Clear();
    }

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (report == null)
            return;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (WorldItemPickup pickup in root.GetComponentsInChildren<WorldItemPickup>(true))
            {
                string id = pickup.WorldPickupID;
                if (string.IsNullOrWhiteSpace(id))
                    throw new BuildFailedException("Missing world pickup ID: " + scene.path + " / " + pickup.name);
                if (buildWorldIds.TryGetValue(id, out string existing))
                    throw new BuildFailedException("Duplicate world pickup ID '" + id + "': " + existing + " and " + scene.path + " / " + pickup.name);
                buildWorldIds.Add(id, scene.path + " / " + pickup.name);
                if (pickup.Item == null)
                {
                    Debug.LogWarning("Missing item definition: " + scene.path + " / " + pickup.name, pickup);
                    continue;
                }
                if (pickup.Quantity < 1)
                    Debug.LogWarning("Invalid pickup quantity: " + scene.path + " / " + pickup.name, pickup);
                if (buildValidatedItems.Add(pickup.Item))
                    foreach (string problem in ItemProblems(pickup.Item))
                        Debug.LogWarning(pickup.Item.name + ": " + problem, pickup.Item);
                if (string.IsNullOrWhiteSpace(pickup.Item.itemID))
                    continue;
                if (buildItemIds.TryGetValue(pickup.Item.itemID, out ItemPickupSO existingItem) && existingItem != pickup.Item)
                    throw new BuildFailedException("Duplicate item ID '" + pickup.Item.itemID + "': " + existingItem.name + " and " + pickup.Item.name);
                buildItemIds[pickup.Item.itemID] = pickup.Item;
            }
        }
    }

}
