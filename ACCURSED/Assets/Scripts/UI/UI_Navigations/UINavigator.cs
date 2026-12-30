using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UINavigator : MonoBehaviour
{
    [Serializable]
    private class NavigationEntry
    {
        public Button button;
        public Button up;
        public Button down;
        public Button left;
        public Button right;
    }

    [Serializable]
    private class SlotEntry : NavigationEntry
    {
        public Sprite highlightSprite;
        [Tooltip("Width in UI units. Set to 0 to fit the slot and use the shared padding.")]
        [Min(0f)] public float highlightWidth;
        [Tooltip("Height in UI units. Set to 0 to fit the slot and use the shared padding.")]
        [Min(0f)] public float highlightHeight;
        [Tooltip("Position relative to the center of the slot, in UI units.")]
        public Vector2 highlightOffset;
        [Tooltip("0 preserves the highlight Image's alpha; 1 is fully transparent.")]
        [Range(0f, 1f)] public float highlightTransparency;
    }

    [Header("Status slots")]
    [SerializeField] private List<SlotEntry> slots = new List<SlotEntry>();
    [SerializeField] private Button firstSlot;
    [SerializeField] private RectTransform slotHighlight;
    [SerializeField] private Vector2 highlightPadding;

    [Header("Unequip popup")]
    [SerializeField] private GameObject popupRoot;
    [SerializeField] private List<NavigationEntry> popupButtons = new List<NavigationEntry>();
    [SerializeField] private Button firstPopupButton;

    [Header("Input")]
    [SerializeField, Min(0f)] private float navigationCooldown = 0.25f;

    private Button selectedSlot;
    private Button selectedPopupButton;
    private bool popupWasOpen;
    private float nextNavigationTime;
    private int enabledFrame;
    private EventSystem eventSystem;
    private Image highlightImage;
    private Sprite defaultHighlightSprite;
    private Color defaultHighlightColor;
    private Vector3 lastMousePosition;
    private readonly List<RaycastResult> raycastResults = new List<RaycastResult>();
    private UIPointerSubscriptions pointerSubscriptions;

    private void Awake()
    {
        if (slotHighlight != null)
        {
            highlightImage = slotHighlight.GetComponent<Image>();
            if (highlightImage != null)
            {
                defaultHighlightSprite = highlightImage.sprite;
                defaultHighlightColor = highlightImage.color;
            }
        }
    }

    private void OnEnable()
    {
        UINavigationInput.Acquire(this);
        if (GlobalUIController.Coordinated)
        {
            if (pointerSubscriptions == null)
                pointerSubscriptions = new UIPointerSubscriptions(OnPointerEntered);
            foreach (SlotEntry entry in slots)
                if (entry != null) pointerSubscriptions.Watch(entry.button);
            foreach (NavigationEntry entry in popupButtons)
                if (entry != null) pointerSubscriptions.Watch(entry.button);
        }
        eventSystem = EventSystem.current;
        enabledFrame = Time.frameCount;
        selectedSlot = firstSlot;
        selectedPopupButton = null;
        popupWasOpen = false;
        nextNavigationTime = 0f;
        lastMousePosition = Input.mousePosition;
        RefreshHighlights();
    }

    private void Start()
    {
        if (eventSystem == null)
            Debug.LogWarning("UINavigator: No active EventSystem was found; mouse selection cannot be synchronized.", this);
        if (FindEntry(slots, firstSlot) == null || FindEntry(popupButtons, firstPopupButton) == null)
            Debug.LogError("UINavigator: Assign the first slot and popup button to entries in their respective lists.", this);
        if (highlightImage == null)
            Debug.LogError("UINavigator: Assign a slot highlight with an Image component.", this);
    }

    private void OnDisable()
    {
        if (pointerSubscriptions != null)
            pointerSubscriptions.Clear();
        UINavigationInput.Release(this);
        eventSystem = null;
        if (slotHighlight != null)
            slotHighlight.gameObject.SetActive(false);
        SetPopupHighlights(null);
    }

    private void Update()
    {
        UINavigationInput.EnsureEventSystem();
        eventSystem = EventSystem.current;
        if (!UINavigationInput.HasFocus(this) || Time.frameCount == enabledFrame)
            return;

        bool popupOpen = popupRoot != null && popupRoot.activeInHierarchy;
        if (popupOpen != popupWasOpen)
        {
            if (popupOpen && StatusUnequipPopup.Instance != null &&
                StatusUnequipPopup.Instance.SelectedSlot != null)
            {
                Button popupSlot = StatusUnequipPopup.Instance.SelectedSlot.GetComponent<Button>();
                if (FindEntry(slots, popupSlot) != null)
                    selectedSlot = popupSlot;
            }
            selectedPopupButton = popupOpen ? firstPopupButton : null;
            popupWasOpen = popupOpen;
            RefreshHighlights();
        }

        if (!GlobalUIController.Coordinated &&
            (Input.mousePosition != lastMousePosition || Input.GetMouseButtonDown(0) ||
             Input.GetMouseButtonDown(1)))
        {
            lastMousePosition = Input.mousePosition;
            SelectUnderPointer(popupOpen);
        }

        Button current = popupOpen ? selectedPopupButton : selectedSlot;
        NavigationEntry entry = popupOpen ? FindEntry(popupButtons, current) : FindEntry(slots, current);
        if (entry == null)
            return;

        if (Time.unscaledTime >= nextNavigationTime)
        {
            Button next = null;
            if (UINavigationInput.Up()) next = entry.up;
            else if (UINavigationInput.Down()) next = entry.down;
            else if (UINavigationInput.Left()) next = entry.left;
            else if (UINavigationInput.Right()) next = entry.right;

            if (next != null && (popupOpen ? FindEntry(popupButtons, next) : FindEntry(slots, next)) != null &&
                next.gameObject.activeInHierarchy && next.IsInteractable())
            {
                Select(next, popupOpen);
                nextNavigationTime = Time.unscaledTime + navigationCooldown;
            }
        }

        if (!UINavigationInput.Submit())
            return;

        current = popupOpen ? selectedPopupButton : selectedSlot;
        if (current == null || !current.gameObject.activeInHierarchy || !current.IsInteractable())
            return;

        StatusItemSlot slot = popupOpen ? null : current.GetComponent<StatusItemSlot>();
        if (slot != null)
            slot.ActivateFromKeyboard();
        else
            current.onClick.Invoke();
    }

    private void OnPointerEntered(Button button)
    {
        if (!UINavigationInput.HasFocus(this) || button == null || !button.IsInteractable())
            return;
        bool popupOpen = popupRoot != null && popupRoot.activeInHierarchy;
        if ((popupOpen ? FindEntry(popupButtons, button) : FindEntry(slots, button)) != null)
            Select(button, popupOpen);
    }

    private void SelectUnderPointer(bool popupOpen)
    {
        if (eventSystem == null)
            return;

        PointerEventData pointer = new PointerEventData(eventSystem) { position = Input.mousePosition };
        raycastResults.Clear();
        eventSystem.RaycastAll(pointer, raycastResults);
        if (raycastResults.Count == 0)
            return;

        Button button = raycastResults[0].gameObject.GetComponentInParent<Button>();
        if (button != null && (popupOpen ? FindEntry(popupButtons, button) : FindEntry(slots, button)) != null &&
            button.IsInteractable())
            Select(button, popupOpen);
    }

    private static T FindEntry<T>(List<T> entries, Button button) where T : NavigationEntry
    {
        if (button == null)
            return null;

        return entries.Find(entry => entry != null && entry.button == button);
    }

    private void Select(Button button, bool popupOpen)
    {
        if (popupOpen)
            selectedPopupButton = button;
        else
            selectedSlot = button;
        RefreshHighlights();
    }

    private void RefreshHighlights()
    {
        if (slotHighlight != null)
        {
            bool show = !popupWasOpen && selectedSlot != null &&
                        selectedSlot.gameObject.activeInHierarchy;
            slotHighlight.gameObject.SetActive(show);
            if (show)
            {
                SlotEntry entry = FindEntry(slots, selectedSlot);
                if (highlightImage != null)
                {
                    highlightImage.sprite = entry != null && entry.highlightSprite != null
                        ? entry.highlightSprite : defaultHighlightSprite;
                    highlightImage.enabled = highlightImage.sprite != null;

                    Color color = defaultHighlightColor;
                    color.a *= 1f - (entry != null ? entry.highlightTransparency : 0f);
                    highlightImage.color = color;
                }

                float width = entry != null ? entry.highlightWidth : 0f;
                float height = entry != null ? entry.highlightHeight : 0f;
                Vector2 offset = entry != null ? entry.highlightOffset : Vector2.zero;
                Vector2 halfSize = new Vector2(
                    width > 0f ? width * 0.5f : highlightPadding.x,
                    height > 0f ? height * 0.5f : highlightPadding.y);

                slotHighlight.SetParent(selectedSlot.transform, false);
                slotHighlight.anchorMin = new Vector2(width > 0f ? 0.5f : 0f, height > 0f ? 0.5f : 0f);
                slotHighlight.anchorMax = new Vector2(width > 0f ? 0.5f : 1f, height > 0f ? 0.5f : 1f);
                slotHighlight.offsetMin = offset - halfSize;
                slotHighlight.offsetMax = offset + halfSize;
                slotHighlight.SetAsLastSibling();
            }
        }

        SetPopupHighlights(popupWasOpen ? selectedPopupButton : null);
    }

    private void SetPopupHighlights(Button selected)
    {
        foreach (NavigationEntry entry in popupButtons)
        {
            if (entry == null || entry.button == null)
                continue;

            ButtonHighlight highlight = entry.button.GetComponent<ButtonHighlight>();
            if (highlight != null)
                highlight.SetKeyboardSelected(entry.button == selected);
        }
    }
}
