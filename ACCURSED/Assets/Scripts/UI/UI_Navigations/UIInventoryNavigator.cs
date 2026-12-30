using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIInventoryNavigator : MonoBehaviour
{
    [SerializeField] private ScrollRect filterScroll;
    [SerializeField] private ScrollRect itemScroll;
    [SerializeField] private RightClickOptions options;
    [SerializeField] private InventoryStorageManager storage;
    [SerializeField] private GameObject filterHighlightPrefab;
    [SerializeField, Min(0f)] private float navigationCooldown = 0.25f;

    private readonly List<Button> filters = new List<Button>();
    private readonly List<Button> items = new List<Button>();
    private readonly List<Button> popupButtons = new List<Button>();
    private readonly List<RaycastResult> raycastResults = new List<RaycastResult>();
    private EventSystem eventSystem;
    private Button selected;
    private Button selectedPopup;
    private int selectedItemIndex;
    private bool popupWasOpen;
    private float nextNavigationTime;
    private int enabledFrame;
    private Vector3 lastMousePosition;
    private RectTransform filterHighlight;
    private UIPointerSubscriptions pointerSubscriptions;

    private void OnEnable()
    {
        if (filterScroll == null || itemScroll == null || options == null || storage == null || filterHighlightPrefab == null ||
            filterScroll.content == null || itemScroll.content == null)
        {
            Debug.LogError("UIInventoryNavigator: Assign both scroll views, the options menu, and inventory storage.", this);
            enabled = false;
            return;
        }

        UINavigationInput.Acquire(this);
        if (GlobalUIController.Coordinated && pointerSubscriptions == null)
            pointerSubscriptions = new UIPointerSubscriptions(OnPointerEntered);
        eventSystem = EventSystem.current;
        enabledFrame = Time.frameCount;
        if (filterHighlight == null)
        {
            GameObject highlight = Instantiate(filterHighlightPrefab, transform);
            filterHighlight = highlight.GetComponent<RectTransform>();
            Image image = highlight.GetComponent<Image>();
            if (filterHighlight == null || image == null)
            {
                Debug.LogError("UIInventoryNavigator: Filter highlight must have a RectTransform and Image.", this);
                Destroy(highlight);
                enabled = false;
                return;
            }
            image.raycastTarget = false;
        }
        storage.InventoryRebuilt += RefreshItems;
        RefreshFilters();
        RefreshItems();
        selected = null;
        selectedPopup = null;
        popupWasOpen = false;
        nextNavigationTime = 0f;
        lastMousePosition = Input.mousePosition;
        if (filters.Count > 0)
            Select(filters[0], false);
        else
            Debug.LogError("UIInventoryNavigator: No filter buttons were found.", this);
    }

    private void OnDisable()
    {
        if (pointerSubscriptions != null)
            pointerSubscriptions.Clear();
        if (storage != null)
            storage.InventoryRebuilt -= RefreshItems;
        SetHighlight(selected, false);
        SetHighlight(selectedPopup, false);
        if (filterHighlight != null)
            filterHighlight.gameObject.SetActive(false);
        if (eventSystem != null)
        {
            if (eventSystem.currentSelectedGameObject != null &&
                eventSystem.currentSelectedGameObject.transform.IsChildOf(transform))
                eventSystem.SetSelectedGameObject(null);
        }
        eventSystem = null;
        UINavigationInput.Release(this);
    }

    private void RefreshFilters()
    {
        filters.Clear();
        foreach (Transform child in filterScroll.content)
        {
            Button button = child.GetComponent<Button>();
            if (button != null && child.GetComponent<InventorySortByButton>() != null)
            {
                filters.Add(button);
                if (GlobalUIController.Coordinated)
                    pointerSubscriptions.Watch(button);
            }
        }
    }

    private void RefreshItems()
    {
        bool itemWasSelected = selected != null && items.Contains(selected);
        if (itemWasSelected)
            SetHighlight(selected, false);

        items.Clear();
        foreach (Transform child in itemScroll.content)
        {
            Inventory_ItemSlot slot = child.GetComponent<Inventory_ItemSlot>();
            Button button = child.GetComponent<Button>();
            if (child.gameObject.activeSelf && slot != null && button != null && slot.BoundItem != null)
            {
                items.Add(button);
                if (GlobalUIController.Coordinated)
                    pointerSubscriptions.Watch(button);
            }
        }

        if (itemWasSelected)
        {
            selected = items.Count > 0 ? items[Mathf.Min(selectedItemIndex, items.Count - 1)] :
                filters.Count > 0 ? filters[0] : null;
            if (!popupWasOpen && selected != null)
                Select(selected, false);
        }
    }

    private void Update()
    {
        UINavigationInput.EnsureEventSystem();
        eventSystem = EventSystem.current;
        if (!UINavigationInput.HasFocus(this) || Time.frameCount == enabledFrame)
            return;

        bool popupOpen = options.GetIsOpen();
        if (popupOpen)
        {
            if (!popupWasOpen && Inventory_ItemSlot.selectedSlot != null)
            {
                Button clickedItem = Inventory_ItemSlot.selectedSlot.GetComponent<Button>();
                if (items.Contains(clickedItem))
                {
                    SetHighlight(selected, false);
                    selected = clickedItem;
                    selectedItemIndex = items.IndexOf(clickedItem);
                }
            }
            RefreshPopupButtons();
            if (!popupWasOpen || !popupButtons.Contains(selectedPopup))
            {
                SetHighlight(selectedPopup, false);
                selectedPopup = null;
                if (popupButtons.Count > 0)
                    Select(TopButton(popupButtons), true);
            }
        }
        else if (popupWasOpen)
        {
            SetHighlight(selectedPopup, false);
            selectedPopup = null;
            if (selected != null)
                Select(selected, false);
        }
        popupWasOpen = popupOpen;

        if (!GlobalUIController.Coordinated &&
            (Input.mousePosition != lastMousePosition || Input.GetMouseButtonDown(0) ||
             Input.GetMouseButtonDown(1)))
        {
            lastMousePosition = Input.mousePosition;
            SelectUnderPointer(popupOpen);
        }

        if (Time.unscaledTime >= nextNavigationTime)
        {
            int horizontal = UINavigationInput.Left() ? -1 : UINavigationInput.Right() ? 1 : 0;
            int vertical = UINavigationInput.Up() ? -1 : UINavigationInput.Down() ? 1 : 0;
            if (horizontal != 0 || vertical != 0)
            {
                Button next = popupOpen ? FindPopupNeighbor(horizontal, vertical) : FindGridNeighbor(horizontal, vertical);
                if (next != null)
                {
                    Select(next, popupOpen);
                    nextNavigationTime = Time.unscaledTime + navigationCooldown;
                }
            }
        }

        if (!UINavigationInput.Submit())
            return;

        Button current = popupOpen ? selectedPopup : selected;
        if (!IsAvailable(current))
            return;

        Inventory_ItemSlot slot = popupOpen ? null : current.GetComponent<Inventory_ItemSlot>();
        if (slot != null && StatusEquipmentSelection.Instance != null && StatusEquipmentSelection.Instance.IsSelecting)
        {
            if (GlobalUIController.Coordinated && eventSystem != null)
                slot.OnPointerClick(new PointerEventData(eventSystem) { button = PointerEventData.InputButton.Left });
            else
                current.onClick.Invoke();
        }
        else if (slot != null && slot.isActiveAndEnabled && eventSystem != null)
            slot.OnPointerClick(new PointerEventData(eventSystem) { button = PointerEventData.InputButton.Right });
        else if (slot == null)
            current.onClick.Invoke();
    }

    private Button FindGridNeighbor(int horizontal, int vertical)
    {
        List<Button> all = new List<Button>(filters);
        all.AddRange(items);
        if (all.Count == 0)
            return null;

        int index = all.IndexOf(selected);
        if (index < 0)
            return all[0];
        if (horizontal != 0)
            return all[(index + horizontal + all.Count) % all.Count];

        GridLayoutGroup grid = itemScroll.content.GetComponent<GridLayoutGroup>();
        int columns = grid != null && grid.constraint == GridLayoutGroup.Constraint.FixedColumnCount
            ? grid.constraintCount
            : grid != null ? Mathf.Max(1, Mathf.FloorToInt(
                (itemScroll.content.rect.width - grid.padding.horizontal + grid.spacing.x + 0.001f) /
                (grid.cellSize.x + grid.spacing.x))) : 1;
        int itemIndex = items.IndexOf(selected);
        int row = itemIndex < 0 ? 0 : itemIndex / columns + 1;
        int column = itemIndex < 0 ? filters.IndexOf(selected) : itemIndex % columns;
        int rowCount = 1 + Mathf.CeilToInt((float)items.Count / columns);
        int nextRow = (row + vertical + rowCount) % rowCount;
        if (nextRow == 0)
            return filters.Count > 0 ? filters[Mathf.Min(column, filters.Count - 1)] : selected;
        int first = (nextRow - 1) * columns;
        return items[Mathf.Min(first + column, Mathf.Min(first + columns, items.Count) - 1)];
    }

    private void RefreshPopupButtons()
    {
        popupButtons.Clear();
        if (options.ui == null)
            return;
        foreach (Button button in options.ui.GetComponentsInChildren<Button>())
        {
            if (IsAvailable(button))
            {
                popupButtons.Add(button);
                if (GlobalUIController.Coordinated)
                    pointerSubscriptions.Watch(button);
            }
        }
    }

    private static Button TopButton(List<Button> buttons)
    {
        Button top = buttons[0];
        foreach (Button button in buttons)
        {
            Vector3 position = button.transform.position;
            Vector3 topPosition = top.transform.position;
            if (position.y > topPosition.y || (Mathf.Approximately(position.y, topPosition.y) && position.x < topPosition.x))
                top = button;
        }
        return top;
    }

    private Button FindPopupNeighbor(int horizontal, int vertical)
    {
        if (selectedPopup == null || popupButtons.Count == 0)
            return null;

        Vector2 direction = new Vector2(horizontal, -vertical);
        Vector2 origin = selectedPopup.transform.position;
        Button nearest = null;
        Button wrap = null;
        float nearestScore = float.PositiveInfinity;
        float wrapScore = float.PositiveInfinity;
        foreach (Button button in popupButtons)
        {
            if (button == selectedPopup)
                continue;
            Vector2 delta = (Vector2)button.transform.position - origin;
            float forward = Vector2.Dot(delta, direction);
            float sideways = Mathf.Abs(delta.x * direction.y - delta.y * direction.x);
            if (forward > 0.01f)
            {
                float score = forward + sideways * 2f;
                if (score < nearestScore) { nearest = button; nearestScore = score; }
            }
            else if (forward < -0.01f)
            {
                float score = forward + sideways * 2f;
                if (score < wrapScore) { wrap = button; wrapScore = score; }
            }
        }
        return nearest != null ? nearest : wrap;
    }

    private void SelectUnderPointer(bool popupOpen)
    {
        if (eventSystem == null)
            return;
        raycastResults.Clear();
        eventSystem.RaycastAll(new PointerEventData(eventSystem) { position = Input.mousePosition }, raycastResults);
        if (raycastResults.Count == 0)
            return;

        GameObject hit = raycastResults[0].gameObject;
        Inventory_ItemSlot slot = hit.GetComponentInParent<Inventory_ItemSlot>();
        Button button = slot != null ? slot.GetComponent<Button>() : hit.GetComponentInParent<Button>();
        if (IsAvailable(button) && (popupOpen ? popupButtons.Contains(button) : filters.Contains(button) || items.Contains(button)))
            Select(button, popupOpen);
    }

    private void OnPointerEntered(Button button)
    {
        if (!UINavigationInput.HasFocus(this) || !IsAvailable(button))
            return;
        bool popupOpen = options.GetIsOpen();
        if (popupOpen)
            RefreshPopupButtons();
        if (popupOpen ? popupButtons.Contains(button) : filters.Contains(button) || items.Contains(button))
            Select(button, popupOpen);
    }

    private void Select(Button button, bool popupOpen)
    {
        SetHighlight(popupOpen ? selectedPopup : selected, false);
        if (popupOpen)
        {
            SetHighlight(selected, false);
            selectedPopup = button;
        }
        else
        {
            selected = button;
            int index = items.IndexOf(button);
            if (index >= 0)
                selectedItemIndex = index;
        }
        SetHighlight(button, true);
        if (filterHighlight != null)
        {
            bool showFilter = !popupOpen && filters.Contains(button);
            filterHighlight.gameObject.SetActive(showFilter);
            if (showFilter)
            {
                filterHighlight.SetParent(button.transform, false);
                filterHighlight.anchorMin = Vector2.zero;
                filterHighlight.anchorMax = Vector2.one;
                filterHighlight.offsetMin = Vector2.zero;
                filterHighlight.offsetMax = Vector2.zero;
                filterHighlight.SetAsLastSibling();
            }
        }
        if (eventSystem != null)
            eventSystem.SetSelectedGameObject(button.gameObject);
        if (!popupOpen)
            ScrollTo(button, filters.Contains(button) ? filterScroll : itemScroll);
    }

    private static bool IsAvailable(Button button)
    {
        return button != null && button.gameObject.activeInHierarchy && button.IsInteractable();
    }

    private static void SetHighlight(Button button, bool value)
    {
        if (button == null)
            return;
        ButtonHighlight highlight = button.GetComponent<ButtonHighlight>();
        if (highlight != null)
            highlight.SetKeyboardSelected(value);
    }

    private static void ScrollTo(Button button, ScrollRect scroll)
    {
        RectTransform viewport = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
        RectTransform target = button.transform as RectTransform;
        if (target == null)
            return;

        Canvas.ForceUpdateCanvases();
        Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, target);
        Rect view = viewport.rect;
        float dx = bounds.min.x < view.xMin ? bounds.min.x - view.xMin :
            bounds.max.x > view.xMax ? bounds.max.x - view.xMax : 0f;
        float dy = bounds.max.y > view.yMax ? bounds.max.y - view.yMax :
            bounds.min.y < view.yMin ? bounds.min.y - view.yMin : 0f;
        float horizontalRange = scroll.content.rect.width - view.width;
        float verticalRange = scroll.content.rect.height - view.height;
        if (scroll.horizontal && horizontalRange > 0f)
            scroll.horizontalNormalizedPosition = Mathf.Clamp01(scroll.horizontalNormalizedPosition + dx / horizontalRange);
        if (scroll.vertical && verticalRange > 0f)
            scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition + dy / verticalRange);
        scroll.StopMovement();
    }
}
