using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsGamePageButton : SettingsMenuSelectable
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private Image highlight;
    private Action onActivate;

    public void Initialize(Action action)
    {
        if (label == null)
            label = GetComponentInChildren<TMP_Text>(true);
        if (highlight == null)
        {
            foreach (Image image in GetComponentsInChildren<Image>(true))
            {
                if (image.gameObject != gameObject)
                {
                    highlight = image;
                    break;
                }
            }
        }
        onActivate = action;

        if (label == null || highlight == null)
        {
            Debug.LogError(name + ": Game page button needs a label and selection highlight.", this);
            enabled = false;
            return;
        }

        SetSelected(false);
    }

    public override void SetSelected(bool selected)
    {
        if (highlight != null)
            highlight.enabled = selected;
    }

    public override void Activate()
    {
        onActivate?.Invoke();
    }

    protected override void OnDisable()
    {
        SetSelected(false);
        base.OnDisable();
    }
}
