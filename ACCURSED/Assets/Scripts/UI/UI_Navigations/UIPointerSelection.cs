using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class UIPointerSelection : MonoBehaviour, IPointerEnterHandler
{
    public event Action<Button> Entered;

    public void OnPointerEnter(PointerEventData eventData)
    {
        Button button = GetComponent<Button>();
        if (button != null)
            Entered?.Invoke(button);
    }
}

internal sealed class UIPointerSubscriptions
{
    private readonly Dictionary<Button, UIPointerSelection> listeners =
        new Dictionary<Button, UIPointerSelection>();
    private readonly Action<Button> callback;

    public UIPointerSubscriptions(Action<Button> callback)
    {
        this.callback = callback;
    }

    public void Watch(Button button)
    {
        if (button == null || listeners.ContainsKey(button))
            return;

        UIPointerSelection listener = button.GetComponent<UIPointerSelection>();

        if (listener == null)
            listener = button.gameObject.AddComponent<UIPointerSelection>();
            
        listener.Entered += callback;
        listeners.Add(button, listener);
    }

    public void Clear()
    {
        foreach (UIPointerSelection listener in listeners.Values)
        {
            if (listener != null)
                listener.Entered -= callback;
        }
        listeners.Clear();
    }
}

internal sealed class UIDialogueChoices
{
    private readonly MonoBehaviour owner;
    private readonly GameObject[] choices;
    private readonly UIPointerSubscriptions pointerSubscriptions;
    private readonly List<Button> available = new List<Button>();
    private Button selected;
    private float nextMoveTime;

    public UIDialogueChoices(MonoBehaviour owner, GameObject[] choices)
    {
        this.owner = owner;
        this.choices = choices;
        pointerSubscriptions = new UIPointerSubscriptions(SelectFromPointer);
        foreach (GameObject choice in choices)
        {
            if (choice != null)
                pointerSubscriptions.Watch(choice.GetComponent<Button>());
        }
    }

    public void Update()
    {
        if (!UINavigationInput.HasFocus(owner) || EventSystem.current == null)
            return;

        available.Clear();
        foreach (GameObject choice in choices)
        {
            if (choice == null || !choice.activeInHierarchy)
                continue;
            Button button = choice.GetComponent<Button>();
            if (button != null && button.IsInteractable())
                available.Add(button);
        }
        if (available.Count == 0)
            return;

        int index = available.IndexOf(selected);
        if (index < 0)
        {
            index = 0;
            Select(available[index]);
        }

        if (Time.unscaledTime >= nextMoveTime)
        {
            int direction = UINavigationInput.Up() || UINavigationInput.Left() ? -1 :
                UINavigationInput.Down() || UINavigationInput.Right() ? 1 : 0;
            if (direction != 0)
            {
                index = (index + direction + available.Count) % available.Count;
                Select(available[index]);
                nextMoveTime = Time.unscaledTime + 0.25f;
            }
        }

        if (UINavigationInput.Submit() && selected != null)
            selected.onClick.Invoke();
    }

    public void Dispose()
    {
        pointerSubscriptions.Clear();
        if (EventSystem.current != null && selected != null &&
            EventSystem.current.currentSelectedGameObject == selected.gameObject)
            EventSystem.current.SetSelectedGameObject(null);
    }

    private void SelectFromPointer(Button button)
    {
        if (UINavigationInput.HasFocus(owner) && button.IsInteractable())
            Select(button);
    }

    private void Select(Button button)
    {
        selected = button;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(button.gameObject);
    }
}
