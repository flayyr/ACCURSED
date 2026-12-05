using UnityEngine;
using UnityEngine.EventSystems;

public class ButtonHighlight : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private GameObject highlight;

    private bool isHighlighted;
    private bool keyboardSelected;
    public bool isEnabled;
    void Awake()
    {
        isHighlighted = false;
        highlight.SetActive(false);
        isEnabled = true;
    }

    void Update()
    {
        
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!isHighlighted && highlight != null && isEnabled)
        {
            ShowHighlight();
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (isHighlighted && highlight != null && isEnabled && !keyboardSelected)
        {
            HideHighlight();
        }
    }

    public void SetKeyboardSelected(bool selected)
    {
        keyboardSelected = selected;
        if (highlight == null || !isEnabled)
            return;

        if (selected)
            ShowHighlight();
        else
            HideHighlight();
    }

    private void ShowHighlight()
    {
        highlight.SetActive(true);
        isHighlighted = true;
    }

    private void HideHighlight()
    {
        highlight.SetActive(false);
        isHighlighted = false;
    }
}
