using UnityEngine;
using TMPro;

public class PromptUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI promptTextUI;

    public void SetText(string text)
    {
        string key = GlobalUIController.Coordinated
            ? SettingsKeybindManager.GetRuntimeBindingDisplayName(SettingsKeybindAction.Interact)
            : "F";
        promptTextUI.text = "[" + key + "] " + text;
    }
}