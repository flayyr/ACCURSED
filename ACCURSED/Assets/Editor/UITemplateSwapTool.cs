using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// This is the tool for replacing old UITemplate instances 
// (later will change to implementing the new UITemplate in a newly created scene)
public static class UITemplateSwapTool
{
    private const string OldPath = "Assets/Prefabs/UI/UITemplate.prefab";
    private const string NewPath = "Assets/Prefabs/UI/UITemplate_New.prefab";

    [MenuItem("Tools/ACCURSED/Swap UITemplate to UITemplate_New (Open Scene)")]
    public static void SwapOpenScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            Debug.LogError("UITemplate swap: leave Play Mode and Prefab Mode first.");
            return;
        }

        int count = Swap(SceneManager.GetActiveScene());
        Debug.Log("UITemplate swap: replaced " + count + " instance(s) in '" + SceneManager.GetActiveScene().name +
                  "'. The scene is NOT saved yet. Check it, then press Ctrl+S (or Ctrl+Z to undo).");
    }

    public static int Swap(Scene scene)
    {
        GameObject newPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NewPath);
        if (newPrefab == null)
        {
            Debug.LogError("UITemplate swap: " + NewPath + " was not found.");
            return 0;
        }

        GlobalUIController prefabController = newPrefab.GetComponentInChildren<GlobalUIController>(true);
        SerializedProperty prefabCoordination = prefabController != null
            ? new SerializedObject(prefabController).FindProperty("coordinateUI") : null;
        if (prefabCoordination == null || !prefabCoordination.boolValue)
        {
            Debug.LogError("UITemplate swap: the new prefab must have UI coordination enabled.");
            return 0;
        }

        List<GameObject> instances = new List<GameObject>();
        List<GameObject> alreadySwapped = new List<GameObject>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                GameObject go = child.gameObject;

                if (PrefabUtility.IsOutermostPrefabInstanceRoot(go) &&
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go) == OldPath)
                    instances.Add(go);
                else if (PrefabUtility.IsOutermostPrefabInstanceRoot(go) &&
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go) == NewPath)
                    alreadySwapped.Add(go);
            }
        }

        PrefabReplacingSettings settings = new PrefabReplacingSettings
        {
            objectMatchMode = ObjectMatchMode.ByHierarchy,
            prefabOverridesOptions = PrefabOverridesOptions.KeepAllPossibleOverrides,
            changeRootNameToAssetName = false,
            logInfo = true
        };

        foreach (GameObject instance in instances)
        {
            PrefabUtility.ReplacePrefabAssetOfPrefabInstance(instance, newPrefab, settings, InteractionMode.UserAction);

            if (instance.name == "UITemplate")
            {
                Undo.RecordObject(instance, "Rename UITemplate");
                instance.name = newPrefab.name;
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            }
            alreadySwapped.Add(instance);
        }

        int configured = 0;
        foreach (GameObject instance in alreadySwapped)
        {
            GlobalUIController controller = instance.GetComponentInChildren<GlobalUIController>(true);
            if (controller == null)
            {
                Debug.LogError("UITemplate swap: instance '" + instance.name + "' has no GlobalUIController.", instance);
                continue;
            }

            SerializedObject serialized = new SerializedObject(controller);
            SerializedProperty enabled = serialized.FindProperty("coordinateUI");
            if (enabled == null)
            {
                Debug.LogError("UITemplate swap: UI coordination setting is unavailable on '" + instance.name + "'.", instance);
                continue;
            }
            if (!enabled.boolValue)
            {
                enabled.boolValue = true;
                serialized.ApplyModifiedProperties();
                PrefabUtility.RecordPrefabInstancePropertyModifications(controller);
                configured++;
            }
        }

        if (configured > 0)
            Debug.Log("UITemplate swap: enabled UI coordination on " + configured + " instance(s).");

        if (instances.Count > 0 || configured > 0)
            EditorSceneManager.MarkSceneDirty(scene);

        return instances.Count;
    }
}
