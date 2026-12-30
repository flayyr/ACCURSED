using System.Collections;
using UnityEngine;

public class StatusPanelController : MonoBehaviour
{
    [SerializeField] private GameObject statusPanel;
    [SerializeField] private GameObject escMenuRoot;

    [SerializeField] private bool openEscMenuWhenStatusCloses = true;
    [SerializeField] private bool hideStatusAtStart = true;

    public bool IsOpen => statusPanel != null && statusPanel.activeSelf;

    private void Start()
    {
        if (hideStatusAtStart && statusPanel != null)
            statusPanel.SetActive(false);
    }

    private void Update()
    {
        if (GlobalUIController.Coordinated)
            return;

        if (StatusEquipmentSelection.Instance != null &&
            StatusEquipmentSelection.Instance.IsSelecting) return;

        if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            if (StatusUnequipPopup.Instance != null && StatusUnequipPopup.Instance.IsOpen)
            {
                StatusUnequipPopup.Instance.Close();
            }
            else
            {
                CloseStatus();
            }
        }
    }

    public void OpenStatus()
    {
        if (GlobalUIController.Coordinated)
            GlobalUIController.Instance.Open(this, HandleBack, true, false, statusPanel);

        if (StatusUnequipPopup.Instance != null) 
            StatusUnequipPopup.Instance.Close();

        if (escMenuRoot != null) 
            escMenuRoot.SetActive(false);

        if (statusPanel != null) 
            statusPanel.SetActive(true);
    }

    public void HideForEquipmentSelection()
    {
        if (statusPanel != null) 
            statusPanel.SetActive(false);
    }

    public void ReturnFromEquipmentSelection()
    {
        if (statusPanel != null) 
            statusPanel.SetActive(true);
    }

    public void CloseStatus()
    {
        if (GlobalUIController.Coordinated)
        {
            if (GlobalUIController.Instance.HasFocus(this) && openEscMenuWhenStatusCloses &&
                escMenuRoot != null && EscMenuController.Instance != null)
                EscMenuController.Instance.OpenMenu();
            GlobalUIController.Instance.Close(this);
        }

        if (StatusUnequipPopup.Instance != null) 
            StatusUnequipPopup.Instance.Close();

        if (statusPanel != null) 
            statusPanel.SetActive(false);

        if (!GlobalUIController.Coordinated && openEscMenuWhenStatusCloses && escMenuRoot != null)
            StartCoroutine(ShowEscMenuNextFrame());
    }

    private IEnumerator ShowEscMenuNextFrame()
    {
        yield return null;

        if (escMenuRoot != null)
            escMenuRoot.SetActive(true);
    }

    private void HandleBack()
    {
        if (StatusEquipmentSelection.Instance != null && StatusEquipmentSelection.Instance.IsSelecting)
            return;
        if (StatusUnequipPopup.Instance != null && StatusUnequipPopup.Instance.IsOpen)
            StatusUnequipPopup.Instance.Close();
        else
            CloseStatus();
    }

    private void OnDestroy()
    {
        if (GlobalUIController.Coordinated)
            GlobalUIController.Instance.Close(this);
    }
}
