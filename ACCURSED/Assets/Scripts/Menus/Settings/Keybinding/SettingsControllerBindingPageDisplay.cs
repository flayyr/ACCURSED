using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsControllerBindingPageDisplay : MonoBehaviour
{
    [Serializable]
    public class BindingEntry
    {
        public SettingsKeybindAction keybindAction;
        public string actionName;

        public BindingEntry(SettingsKeybindAction action, string displayName)
        {
            keybindAction = action;
            actionName = displayName;
        }
    }

    [Serializable]
    public class BindingSection
    {
        public string sectionTitle;
        public List<BindingEntry> entries = new List<BindingEntry>();

        public BindingSection(string title, List<BindingEntry> bindings)
        {
            sectionTitle = title;
            entries = bindings;
        }
    }

    [Header("Page References")]
    [SerializeField] private RectTransform contentRoot;
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private Image pageIcon;
    [SerializeField] private Sprite pageIconSprite;
    [SerializeField] private GameObject controllerDisplay;
    [SerializeField] private GameObject bindingList;
    [SerializeField] private Image controllerImage;

    [Header("Prefabs")]
    [SerializeField] private GameObject sectionHeaderPrefab;
    [SerializeField] private SettingsControllerBindingRow rowPrefab;

    [Header("Displayed Sections")]
    [SerializeField] private List<BindingSection> sections = new List<BindingSection>();

    private bool hasBuilt;

    private void OnEnable()
    {
        if (controllerImage != null)
            controllerImage.enabled = controllerImage.sprite != null;

        if (controllerDisplay != null && bindingList != null)
        {
            bindingList.SetActive(false);
            controllerDisplay.SetActive(true);
        }

        if (pageIcon != null && pageIconSprite != null)
            pageIcon.sprite = pageIconSprite;

        if (!Application.isPlaying)
            return;

        if (!hasBuilt && !InitializeExistingRows())
            BuildDisplay();

        StartCoroutine(ResetScrollNextFrame());
    }

    public bool IsShowingBindings
    {
        get { return bindingList != null && bindingList.activeSelf; }
    }

    public void ShowBindings()
    {
        SetBindingListVisible(true);
    }

    public bool ReturnToControllerDisplay()
    {
        if (!IsShowingBindings)
            return false;

        SetBindingListVisible(false);
        return true;
    }

    private void SetBindingListVisible(bool visible)
    {
        if (controllerDisplay == null || bindingList == null)
        {
            Debug.LogWarning(name + ": Assign the controller display and binding list.", this);
            return;
        }

        controllerDisplay.SetActive(!visible);
        bindingList.SetActive(visible);
        SettingsMenuNavigator navigator = GetComponentInParent<SettingsMenuNavigator>();
        if (navigator != null)
            navigator.RefreshGeneratedOptions();
        else
            Debug.LogWarning(name + ": No SettingsMenuNavigator was found in the parent hierarchy.", this);
    }

    public string GetActionName(SettingsKeybindAction action)
    {
        if (sections != null)
        {
            foreach (BindingSection section in sections)
            {
                if (section == null || section.entries == null)
                    continue;

                foreach (BindingEntry entry in section.entries)
                {
                    if (entry != null && entry.keybindAction == action &&
                        !string.IsNullOrWhiteSpace(entry.actionName))
                        return entry.actionName;
                }
            }
        }

        return action.ToString();
    }

    [ContextMenu("Build Display")]
    public void BuildDisplay()
    {
        if (contentRoot == null || sectionHeaderPrefab == null || rowPrefab == null)
        {
            Debug.LogWarning(name + ": Assign the content root, section header, and controller row prefab.", this);
            return;
        }

        if (sections == null || sections.Count == 0)
            sections = CreateDefaultSections();

        ClearDisplay();
        foreach (BindingSection section in sections)
        {
            if (section == null)
                continue;

            GameObject header = Instantiate(sectionHeaderPrefab, contentRoot);
            header.name = "Section - " + section.sectionTitle;
            TMP_Text headerText = header.GetComponentInChildren<TMP_Text>(true);
            if (headerText != null)
                headerText.text = section.sectionTitle;

            if (section.entries == null)
                continue;

            foreach (BindingEntry entry in section.entries)
            {
                if (entry == null)
                    continue;

                SettingsControllerBindingRow row = Instantiate(rowPrefab, contentRoot);
                row.name = "Row - " + (string.IsNullOrWhiteSpace(entry.actionName)
                    ? entry.keybindAction.ToString() : entry.actionName);
                row.Initialize(entry.keybindAction, entry.actionName);
            }
        }

        hasBuilt = true;
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(contentRoot);
        if (scrollRect != null)
            scrollRect.verticalNormalizedPosition = 1f;
        if (Application.isPlaying)
            StartCoroutine(RefreshNavigatorNextFrame());
    }

    private bool InitializeExistingRows()
    {
        if (contentRoot == null)
            return false;

        SettingsControllerBindingRow[] rows = contentRoot.GetComponentsInChildren<SettingsControllerBindingRow>(true);
        if (rows.Length == 0)
            return false;

        if (sections == null || sections.Count == 0)
            sections = CreateDefaultSections();

        List<BindingEntry> entries = new List<BindingEntry>();
        foreach (BindingSection section in sections)
        {
            if (section == null || section.entries == null)
                continue;

            foreach (BindingEntry entry in section.entries)
            {
                if (entry != null)
                    entries.Add(entry);
            }
        }

        if (rows.Length != entries.Count)
        {
            Debug.LogWarning(name + ": Controller row count does not match the configured entries.", this);
            return true;
        }

        for (int i = 0; i < rows.Length; i++)
        {
            string entryName = string.IsNullOrWhiteSpace(entries[i].actionName)
                ? entries[i].keybindAction.ToString() : entries[i].actionName;
            if (rows[i].name != "Row - " + entryName)
            {
                Debug.LogWarning(name + ": Controller rows do not match the configured entry order.", rows[i]);
                return true;
            }
        }

        for (int i = 0; i < rows.Length; i++)
            rows[i].Initialize(entries[i].keybindAction, entries[i].actionName);

        hasBuilt = true;
        StartCoroutine(RefreshNavigatorNextFrame());
        return true;
    }

    [ContextMenu("Clear Display")]
    public void ClearDisplay()
    {
        if (contentRoot == null)
            return;

        for (int i = contentRoot.childCount - 1; i >= 0; i--)
        {
            GameObject child = contentRoot.GetChild(i).gameObject;
            child.SetActive(false);
            if (Application.isPlaying)
                Destroy(child);
            else
                DestroyImmediate(child);
        }
        hasBuilt = false;
    }

    [ContextMenu("Load Controller Defaults")]
    public void LoadControllerDefaults()
    {
        sections = CreateDefaultSections();
        hasBuilt = false;
        if (Application.isPlaying && isActiveAndEnabled && !InitializeExistingRows())
            BuildDisplay();
    }

    private static List<BindingSection> CreateDefaultSections()
    {
        return new List<BindingSection>
        {
            new BindingSection("Game", new List<BindingEntry>
            {
                new BindingEntry(SettingsKeybindAction.MoveForwards, "Move Forward"),
                new BindingEntry(SettingsKeybindAction.MoveBackwards, "Move Backward"),
                new BindingEntry(SettingsKeybindAction.MoveLeft, "Move Left"),
                new BindingEntry(SettingsKeybindAction.MoveRight, "Move Right"),
                new BindingEntry(SettingsKeybindAction.Dodge, "Dodge"),
                new BindingEntry(SettingsKeybindAction.Sprint, "Sprint"),
                new BindingEntry(SettingsKeybindAction.Walk, "Walk")
            }),
            new BindingSection("Actions", new List<BindingEntry>
            {
                new BindingEntry(SettingsKeybindAction.Attack, "Attack"),
                new BindingEntry(SettingsKeybindAction.HeavyAttack, "Heavy Attack"),
                new BindingEntry(SettingsKeybindAction.Parry, "Parry"),
                new BindingEntry(SettingsKeybindAction.Heal, "Heal"),
                new BindingEntry(SettingsKeybindAction.UseItem, "Use Item"),
                new BindingEntry(SettingsKeybindAction.Remembrance, "Remembrance"),
                new BindingEntry(SettingsKeybindAction.Vestige, "Vestige"),
                new BindingEntry(SettingsKeybindAction.Interact, "Interact")
            }),
            new BindingSection("Interface", new List<BindingEntry>
            {
                new BindingEntry(SettingsKeybindAction.Menu, "Menu"),
                new BindingEntry(SettingsKeybindAction.HUD, "HUD")
            })
        };
    }

    private IEnumerator ResetScrollNextFrame()
    {
        yield return null;
        Canvas.ForceUpdateCanvases();
        if (contentRoot != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRoot);
        if (scrollRect != null)
            scrollRect.verticalNormalizedPosition = 1f;
    }

    private IEnumerator RefreshNavigatorNextFrame()
    {
        yield return null;
        Canvas.ForceUpdateCanvases();
        if (contentRoot != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRoot);
        SettingsMenuNavigator navigator = GetComponentInParent<SettingsMenuNavigator>();
        if (navigator != null)
            navigator.RefreshGeneratedOptions();
        else
            Debug.LogWarning(name + ": No SettingsMenuNavigator was found in the parent hierarchy.", this);
    }
}
