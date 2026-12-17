using TMPro;
using UnityEngine;

public class SettingsControllerChangeBindingsButton : SettingsMenuSelectable
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color selectedColor = Color.yellow;

    public override void SetSelected(bool selected)
    {
        if (label != null)
            label.color = selected ? selectedColor : normalColor;
    }

    protected override void OnDisable()
    {
        SetSelected(false);
        base.OnDisable();
    }

    public override void Activate()
    {
        SettingsControllerBindingPageDisplay page = GetComponentInParent<SettingsControllerBindingPageDisplay>();
        if (page == null)
        {
            Debug.LogWarning(name + ": No controller binding page was found in the parent hierarchy.", this);
            return;
        }

        page.ShowBindings();
    }
}
