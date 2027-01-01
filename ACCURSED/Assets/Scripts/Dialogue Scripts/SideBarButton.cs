using SaintsField;
using UnityEngine;

public class SideBarButton : MonoBehaviour
{
    public int buttonNum;

    public GameObject parent;

    public NPCDialogue tempHolder;

    //public bool giveQuest;

    [SerializeField]
    private GameObject sideBar;

    private void Start()
    {
        if(parent == null)
        {
            this.gameObject.SetActive(false);
        }
    }

    public void onClick()
    {
        //Debug.Log(sideBar.GetComponent<SideBar>().tempDialogue[sideBar.GetComponent<SideBar>().tempRefIndex]);
        //Debug.Log(sideBar.GetComponent<SideBar>().buttonClicked);

        if(buttonNum != -2)
            parent.GetComponent<SideBar>().tempDialogue = tempHolder;
        sideBar.GetComponent<SideBar>().buttonClicked = buttonNum;

        //sideBar.GetComponent<SideBar>().tempDialogue[sideBar.GetComponent<SideBar>().tempRefIndex] = tempHolder;

        unfreezePlayer();

        this.gameObject.SetActive(false);

        //sideBar.GetComponent<SideBar>().tempDialogue[sideBar.GetComponent<SideBar>().tempRefIndex] = tempHolder;
    }

    private void unfreezePlayer()
    {
        // In coordinated scenes, the coordinator releases its control block when the dialogue owner closes.
        if (!GlobalUIController.Coordinated && PersistentPlayer.playerDataInstance != null)
        {
            PersistentPlayer.playerDataInstance.SetControlEnabled(true);
        }
    }

    private void OnDisable()
    {
        if (buttonNum != -2)
            parent.GetComponent<SideBar>().tempDialogue = tempHolder;
        tempHolder = null;
    }

}
