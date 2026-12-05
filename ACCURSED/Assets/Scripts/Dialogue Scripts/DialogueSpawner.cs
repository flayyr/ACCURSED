using System;
using System.Collections.Generic;
//using System.Reflection;
//using Unity.VisualScripting;
//using UnityEditor.Rendering;
using UnityEngine;
//using UnityEngine.Networking;
using static NPCManager;

public class DialogueSpawner : MonoBehaviour
{

    [Header("Reference to the textbox prefab that should spawn")]
    [SerializeField]
    public GameObject textBoxPrefab;
    [Header("Refernece to the sidebar prefab that should spawn")]
    [SerializeField]
    private GameObject sideBarPrefab;

    [Header("main dialogue, not quest")]
    [SerializeField]
    public List<NPCDialogue> baseText;

    [Header("insert DEFAULT/FIRST sidebar here \n only fill out with initial side bar information")]
    [SerializeField] protected List<sideBarCustomization> sideBarFirst = new List<sideBarCustomization>();


    [Serializable]
   public class triggeredDialogue
    {
        public List<NPCDialogue> questText;
    }

    [Header("This section is for checking quest progress FOR TEXTBOX \n fill in with JUST name of variable \n example: exampleQuestStarted \n in order please")]
    [SerializeField]
    private string[] varNames;

    //[Header("this is for checking if player has an item \n LEAVE EMPTY IF NPC DOESNT NEED TO CHECK \n MUST MATCH VARNAMES")]
    //[SerializeField]
    //private string[] itemIDs;

    [Header("This section is for checking variables FOR SIDEBAR \n fill in with JUST name of variable \n example: exampleQuestStarted \n in order please")]
    [SerializeField]
    private string[] sideBarVarNames;

    [Header("insert quest dialogues here \n MUST MATCH ORDER OF QUEST VARIABLES")]
    [SerializeField] protected List<triggeredDialogue> triggeredDialogues = new List<triggeredDialogue>();

    [Serializable]
    public class sideBarCustomization
    {
        [Header("For side bar NPC name")]
        [SerializeField]
        public string sideBarNPCName;

        [Header("one box per option, tick if that option should lead \n to shop, MAX 4")]
        [SerializeField]
        public bool[] sidebarOptions;

        [Header("what should each of the sidebar buttons say?")]
        [SerializeField]
        public string[] sideBarButtonNames;

        [Header("IF THERE ARE MULTIPLE CONVERSATIONS \n should be same amount of options \n give shop a slot but leave it blank \n max of four options")]
        [SerializeField]
        public List<NPCDialogue> sidebarDialogues;
    }

    [Header("insert customized sidebar stuff here")]
    [SerializeField] protected List<sideBarCustomization> sideBarCustomizations = new List<sideBarCustomization>();

    //[Header("DONT TOUCH THESE")]
    [HideInInspector]
    public bool sidebarRunnin;
    [HideInInspector] 
    public int baseIndex;
    [HideInInspector] public int baseSideDex;
    [HideInInspector] 
    public List<NPCDialogue> placeholder;
    [HideInInspector] public NPCDialogue placeholderOptions;
    [HideInInspector] public List<NPCDialogue> highway;

    [HideInInspector] public List<NPCDialogue> inUse;
    private PlayerInventory inven;

    //[SerializeField]
    [HideInInspector] 
    public bool[] tempRefVars;
    [HideInInspector] public bool[] tempRefSideVars;

    //[Header("ignore this")]
    //[SerializeField]
    [HideInInspector] public List<NPCDialogue> tempDialogueHolder;

    private void Start()
    {
        inven = GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerInventory>();
        placeholder = baseText;

        var i = 0;
        var j = 0;

        tempRefVars = new bool[varNames.Length];

        foreach (string var in varNames)
        {
            //checking if the key exists in dictionary and setting value accordingly
            if (!QuestVarHolder.instance.questBools.ContainsKey(var))
            {
                tempRefVars[i] = QuestVarHolder.instance.questBools[var];
                i++;
            }
            //if key does not exist in dictionary, compare it to item ID given and check inventory value
            else
            {
                tempRefVars[i] = inven.HasItem(var);
                i++;
            }
        }

        tempRefSideVars = new bool[sideBarVarNames.Length];

        foreach (string var in sideBarVarNames)
        {
            //checking if the key exists in dictionary and setting value accordingly
            if (!QuestVarHolder.instance.questBools.ContainsKey(var))
            {
                tempRefVars[j] = QuestVarHolder.instance.questBools[var];
                j++;
            }
            //if key does not exist in dictionary, compare it to item ID given and check inventory value
            else
            {
                tempRefVars[j] = inven.HasItem(var);
                j++;
            }
            //j++;
        }
    }

    public void spawnSideBar()
    {
        var tIndex = 0;

        //Debug.Log("yo");

        sideBarPrefab.GetComponent<SideBar>().NPCName = sideBarFirst[tIndex].sideBarNPCName;
        sideBarPrefab.GetComponent<SideBar>().buttonClicked = -3;
        sideBarPrefab.GetComponent<SideBar>().dialogueOrShop = sideBarFirst[tIndex].sidebarOptions;
        sideBarPrefab.GetComponent<SideBar>().bunchaDialogues = sideBarFirst[tIndex].sidebarDialogues;
        sideBarPrefab.GetComponent<SideBar>().buttonName = sideBarFirst[tIndex].sideBarButtonNames;
        sideBarPrefab.GetComponent<SideBar>().refTextbox = textBoxPrefab;
        sideBarPrefab.GetComponent<SideBar>().refParent = this.gameObject;

        foreach (string varName in sideBarVarNames)
        {
            if (QuestVarHolder.instance.questBools.ContainsKey(varName))
            {
                if (QuestVarHolder.instance.questBools[varName] != tempRefSideVars[tIndex])
                {
                    //Debug.Log("yo");
                    //baseIndex = 0;
                    tempRefSideVars[tIndex] = QuestVarHolder.instance.questBools[varName];
                }
            }
            else if (inven.HasItem(varName) != tempRefSideVars[tIndex])
            {
                tempRefSideVars[tIndex] = inven.HasItem(varName);
            }

            if (QuestVarHolder.instance.questBools[varName] && QuestVarHolder.instance.questBools.ContainsKey(varName))
            {
                //Debug.Log("or this");
                //Debug.Log(tIndex);
                sideBarPrefab.GetComponent<SideBar>().NPCName = sideBarCustomizations[tIndex].sideBarNPCName;
                sideBarPrefab.GetComponent<SideBar>().buttonClicked = -3;
                sideBarPrefab.GetComponent<SideBar>().dialogueOrShop = sideBarCustomizations[tIndex].sidebarOptions;
                sideBarPrefab.GetComponent<SideBar>().bunchaDialogues = sideBarCustomizations[tIndex].sidebarDialogues;
                sideBarPrefab.GetComponent<SideBar>().buttonName = sideBarCustomizations[tIndex].sideBarButtonNames;
                sideBarPrefab.GetComponent<SideBar>().refTextbox = textBoxPrefab;
                sideBarPrefab.GetComponent<SideBar>().refParent = this.gameObject;
            }
            else if (inven.HasItem(varName))
            {
                sideBarPrefab.GetComponent<SideBar>().NPCName = sideBarCustomizations[tIndex].sideBarNPCName;
                sideBarPrefab.GetComponent<SideBar>().buttonClicked = -3;
                sideBarPrefab.GetComponent<SideBar>().dialogueOrShop = sideBarCustomizations[tIndex].sidebarOptions;
                sideBarPrefab.GetComponent<SideBar>().bunchaDialogues = sideBarCustomizations[tIndex].sidebarDialogues;
                sideBarPrefab.GetComponent<SideBar>().buttonName = sideBarCustomizations[tIndex].sideBarButtonNames;
                sideBarPrefab.GetComponent<SideBar>().refTextbox = textBoxPrefab;
                sideBarPrefab.GetComponent<SideBar>().refParent = this.gameObject;
            }
                tIndex++;
        }

        if (textBoxPrefab.activeInHierarchy)
        {
            textBoxPrefab.SetActive(false);
        }

        if (!sideBarPrefab.activeInHierarchy)
        {
            sideBarPrefab.SetActive(true); 
        }
    }

    public void spawnText()
    {

        var tIndex = 0;

        textBoxPrefab.GetComponent<Textbox>().refSpawner = this.gameObject;

        foreach (string var in varNames)
        {
            //Debug.Log(tIndex);
            //if (var != "")
            //{
                if (QuestVarHolder.instance.questBools.ContainsKey(var))
                {
                    //Debug.Log("happened: " + var);
                    if (QuestVarHolder.instance.questBools[var] != tempRefVars[tIndex])
                    {
                        baseIndex = 0;
                        //Debug.Log("this is resetting");
                        tempRefVars[tIndex] = QuestVarHolder.instance.questBools[var];
                    }
                }
                else if (!inven.HasItem(var)) //!= tempRefSideVars[tIndex])
                {
                    //Debug.Log("item check: " + var);
                    //Debug.Log(tempRefSideVars[0]);
                    baseIndex = 0;
                    tempRefVars[tIndex] = inven.HasItem(var);
                    //tempRefSideVars[tIndex] = inven.HasItem(var);
                    //Debug.Log(tempRefSideVars[tIndex]);
                    //Debug.Log(inven.HasItem(var));
                    //tempRefVars[tIndex] = QuestVarHolder.instance.questBools[var];
                }

                if (QuestVarHolder.instance.questBools.ContainsKey(var))
                {
                    if (QuestVarHolder.instance.questBools[var])
                    {
                        //inUse = triggeredDialogues[tIndex].questText;
                        var source = triggeredDialogues[tIndex].questText;
                        if (source != null && !ReferenceEquals(placeholder, source))
                        {
                            inUse = new List<NPCDialogue>(source);
                            placeholder = new List<NPCDialogue>(source);
                        }
                    }
                }
                else if (inven.HasItem(var))
                {
                    var source = triggeredDialogues[tIndex].questText;
                    if (source != null && !ReferenceEquals(placeholder, source))
                    {
                        inUse = new List<NPCDialogue>(source);
                        placeholder = new List<NPCDialogue>(source);
                    }
                }
            //}

            tIndex++;
        }

        //activeAndClear();

    }

    public void activeAndClear()
    {
        //textBoxPrefab.GetComponent<Textbox>().npcText.Clear();
        textBoxPrefab.GetComponent<Textbox>().npcText = new List<NPCDialogue>(placeholder);

        if (!textBoxPrefab.activeInHierarchy)
        {
            textBoxPrefab.SetActive(true);
        }
    }

    public void checkInput()
    {

        if (!textBoxPrefab.activeInHierarchy && !sideBarPrefab.activeInHierarchy)
        {
            if (Input.GetKeyDown(KeyCode.F))
            {
                //Debug.Log("happening");
                spawnText();
                activeAndClear();
                //baseIndex++;
            }
        }
    }

    //COMMENT OUT LATER THIS IS FOR TESTING PURPOSES
    
    /*public void Update()
    {
        checkInput();
    }
    */

}
