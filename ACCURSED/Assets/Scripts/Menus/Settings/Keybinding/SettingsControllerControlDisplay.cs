using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
public class SettingsControllerControlDisplay : MonoBehaviour
{
    [Tooltip("The physical control represented by this label.")]
    [SerializeField] private SettingsControllerControl control;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text actionText;

    private SettingsControllerBindingManager manager;
    private SettingsControllerBindingPageDisplay page;
    private SettingsControllerControl displayedControl;

    private void OnEnable()
    {
#if UNITY_EDITOR
        if (!Application.IsPlaying(gameObject))
        {
            QueueEditorRefresh();
            return;
        }
#endif
        manager = GetComponentInParent<SettingsControllerBindingManager>();
        page = GetComponentInParent<SettingsControllerBindingPageDisplay>();
        if (manager == null || page == null)
        {
            Debug.LogWarning(name + ": Controller control display needs a binding manager and controller page in its parent hierarchy.", this);
            return;
        }

        manager.BindingsChanged += RefreshDisplay;
        RefreshDisplay();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        QueueEditorRefresh();
    }

    private void QueueEditorRefresh()
    {
        UnityEditor.EditorApplication.delayCall -= RefreshInEditor;
        UnityEditor.EditorApplication.delayCall += RefreshInEditor;
    }

    private void RefreshInEditor()
    {
        if (this == null || Application.IsPlaying(gameObject) || UnityEditor.EditorUtility.IsPersistent(this))
            return;

        manager = GetComponentInParent<SettingsControllerBindingManager>(true);
        page = GetComponentInParent<SettingsControllerBindingPageDisplay>(true);
        if (manager != null && page != null)
            RefreshDisplay();
    }
#endif

    private void OnDisable()
    {
        if (manager != null)
            manager.BindingsChanged -= RefreshDisplay;
    }

    private void Update()
    {
        if (Application.IsPlaying(gameObject) && manager != null && page != null && displayedControl != control)
            RefreshDisplay();
    }

    private void RefreshDisplay()
    {
        displayedControl = control;
        if (icon != null)
        {
            icon.sprite = manager.GetIcon(control);
            icon.enabled = icon.sprite != null;
        }

        if (actionText == null)
            return;

        List<string> actions = new List<string>();
        if (control != SettingsControllerControl.None)
        {
            foreach (SettingsKeybindAction action in Enum.GetValues(typeof(SettingsKeybindAction)))
            {
                if (manager.GetBinding(action) == control)
                    actions.Add(page.GetActionName(action));
            }
        }
        actionText.text = actions.Count == 0 ? "Unbound" : string.Join(", ", actions);
    }
}
