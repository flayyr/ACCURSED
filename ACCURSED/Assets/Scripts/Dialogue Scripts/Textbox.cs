using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

public class Textbox : MonoBehaviour
{
    [Header("References")]
    [Header("This stores the main text")]
    public List<NPCDialogue> npcText;
    [Header("This stores branching dialogue")]
    public List<NPCDialogue> npcTextBranches;

    private int npcTextBranchNum;

    [Header("This stores the text object to display unto")]
    [SerializeField]
    private TextMeshProUGUI textDisplay;
    //private Canvas canv;
    private AudioSource source;

    public int index = 0;

    public int baseIndexRef;

    //private NPCDialogue tempRefRef;

    private bool typing = true;

    [SerializeField]
    private KeyCode inputKey;

    [SerializeField]
    private bool stopAudio;

    [Header("This holds the parent object for the buttons")]
    [SerializeField]
    private GameObject options;

    [Header("Usually this hides the text and background of the textbox \n but you can change it to just hide \n one or the other")]
    [SerializeField]
    private GameObject textBoxAndText;

    [Header("These are the button objects for multiple choices")]
    [SerializeField]
    private GameObject[] buttons;

    [HideInInspector]
    public List<NPCDialogue> secretHolder;
    [HideInInspector]
    public bool dodo;

    private int randomizer;

    //[SerializeField]
    //private GameObject refQuest;

    //private NPCDialogue tempHolder;

    //[HideInInspector]
    public int indexRefTemp;

    [HideInInspector]
    public bool special;

    public GameObject refSpawner;

    private PlayerInventory inven;


    //the coroutine that is currently running
    private Coroutine runningCo;
    private UIDialogueChoices coordinatedChoices;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        //canv = GetComponent<Canvas>();
    }

    private void OnEnable()
    {
        if (GlobalUIController.Coordinated)
        {
            // Keep the textbox on the shared focus stack and register its existing choice buttons for navigation.
            GlobalUIController.Instance.Open(this, null, true, false, gameObject);
            UINavigationInput.Acquire(this);
            coordinatedChoices = new UIDialogueChoices(this, buttons);
        }
        stuff();
        //canv.scaleFactor = 0;
    }

    public void stuff()
    {
        baseIndexRef = refSpawner.GetComponent<DialogueSpawner>().baseIndex;

        //tempRefRef = npcText[0];


        if (baseIndexRef >= npcText.Count)
        {
            baseIndexRef = npcText.Count - 1;
        }

        if (npcText[baseIndexRef].branches != null)
        {
            npcTextBranches = npcText[baseIndexRef].branches;
            npcTextBranchNum = npcTextBranches.Count;
            for (var i = 0; i < npcTextBranchNum; i++)
            {
                buttons[i].gameObject.GetComponent<DialogueOption>().branchedText = npcTextBranches[i];
            }
        }

        index = 0;
        typing = false;

        if (npcText[baseIndexRef].randomize)
        {
            randomizer = Random.Range(0, npcText[baseIndexRef].dialogueList.Length);
        }
        nextSentence();
    }

    private void unfreezePlayer()
    {
        if (!GlobalUIController.Coordinated && PersistentPlayer.playerDataInstance != null)
        {
            PersistentPlayer.playerDataInstance.SetControlEnabled(true);
        }
    }

    private void OnDisable()
    {
        if (coordinatedChoices != null)
        {
            // Clean up owner-specific input state when this dialogue closes.
            coordinatedChoices.Dispose();
            coordinatedChoices = null;
            UINavigationInput.Release(this);
        }
        if (GlobalUIController.Coordinated)
            GlobalUIController.Instance.Close(this);
        npcText.Clear();
        unfreezePlayer();
        index = 0;
        randomizer = 0;
        setSpecial();
    }

    public void nextSentence()
    {
        if (index < npcText[baseIndexRef].dialogueList.Length)
        {
            runningCo = StartCoroutine(WriteSentence());
        }
        else
        {
            index = 0;
            //npcText = null;
            gameObject.SetActive(false);
        }
    }

    IEnumerator WriteSentence()
    {
        if (npcText[baseIndexRef].randomize)
        {
            textDisplay.text = npcText[baseIndexRef].dialogueList[randomizer];
        }
        else if (!npcText[baseIndexRef].randomize)
        {
            textDisplay.text = npcText[baseIndexRef].dialogueList[index];
        }
        index++;

        yield return null;
    }

    void nextSentenceSkip()
    {
        if (index < npcText[baseIndexRef].dialogueList.Length && index != npcText[baseIndexRef].branchNum)
        {
            StartCoroutine(SkipSentence());
        }

        else if(npcText[baseIndexRef].branching && index == npcText[baseIndexRef].branchNum)
        {
            index = 0;
            textBoxAndText.SetActive(false);

            for (var i = 0; i < npcTextBranchNum; i++)
            {
                buttons[i].gameObject.SetActive(true);
                buttons[i].gameObject.transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = buttons[i].gameObject.GetComponent<DialogueOption>().branchedText.ButtonText;

                if (buttons.Length == 3)
                {
                    if (i == 2)
                    {
                        buttons[i].gameObject.GetComponent<RectTransform>().anchoredPosition = new Vector3(0f, buttons[i].gameObject.GetComponent<RectTransform>().anchoredPosition.y);
                    }
                }

            }
        }
        else if (npcText[baseIndexRef].sideBarOrNot && index == npcText[baseIndexRef].summonSidebar)
        {
            //Debug.Log("textbox working fine");
            refSpawner.GetComponent<DialogueSpawner>().baseIndex++;
            refSpawner.GetComponent<DialogueSpawner>().spawnSideBar();
        }

        else if (!npcText[baseIndexRef].branching)
        {
            index = 0;

            npcTextBranches = null;

            //i dont really wanna touch this anymore, it works, 
            //and i fear that the load bearing comment will bring this system crashing to the ground
            if (baseIndexRef < npcText.Count - 1 && !special)
            {
                //baseIndexRef += 1;
            }

            refSpawner.GetComponent<DialogueSpawner>().baseIndex++;

            //if npc has a variable to be set true, set it here
            if (npcText[baseIndexRef].varName != "")
            {
                var temp = npcText[baseIndexRef].varName;
                {
                    QuestVarHolder.instance.questBools[temp] = true;
                    Debug.Log(QuestVarHolder.instance.questBools[temp]);
                    QuestVarHolder.instance.updateSaveState();
                }
            }

            /*
            if (npcText[baseIndexRef].itemGiveID != "")
            {

                var temp = GameObject.Find("TEMPTEMPTEMP");
                //temp.GetComponent<>
                //temp.SetActive(true);

            }
            */

            //handles taking/giving money from the player via dialogue
            if(npcText[baseIndexRef].moneyGive != 0)
            {
                CurrencyManager.AddCurrency(npcText[baseIndexRef].moneyGive);
            }

            if(npcText[baseIndexRef].moneyTake != 0)
            {
                CurrencyManager.SubtractCurrency(npcText[baseIndexRef].moneyTake);
            }

            //turns on an object if needed
            if (!string.IsNullOrEmpty( npcText[baseIndexRef].objectNameToActivate))
            {
                //Instantiate(npcText[baseIndexRef].objectToActivate).transform.position = new Vector3(-280.1004f, 89.36312f, 0);
                GameObject toActivateGameObject = GameObject.Find(npcText[baseIndexRef].objectNameToActivate);
                if (toActivateGameObject != null) {
                    toActivateGameObject.GetComponent<FeorBossStartTrigger>().StartFight();
                } else {
                    Debug.LogError("cant find the game object to activate called "+ npcText[baseIndexRef].objectNameToActivate);
                }
            }

            //kills the gameobject
            if (npcText[baseIndexRef].kill)
            {
                //refSpawner.gameObject.GetComponent<DialogueSpawner>().On = false;
                refSpawner.gameObject.SetActive(false);
            }

            gameObject.SetActive(false);
        }

    }

    public void setSpecial()
    {

        var temper = (refSpawner.GetComponent<DialogueSpawner>().highway);
        //refSpawner.GetComponent<DialogueSpawner>().placeholder = temper;
        if (refSpawner.GetComponent<DialogueSpawner>().highway != null && temper.Count > 0)
        {
            //npcText = temper;
            refSpawner.GetComponent<DialogueSpawner>().placeholder = temper;
        }


        if (special)
        {
            refSpawner.GetComponent<DialogueSpawner>().baseIndex--;
            baseIndexRef = indexRefTemp;
            indexRefTemp = 0;
            special = false;
        }
    }

    IEnumerator SkipSentence()
    {
        textDisplay.text = npcText[baseIndexRef].dialogueList[index];
        if (npcText[baseIndexRef].randomize)
        {
            //index = npcText[baseIndexRef].dialogueList.Length - 1;
            index++;
        }
        else if (!npcText[baseIndexRef].randomize)
        {
            index++;
        }
            yield return null;
    }


    void Update()
    {
        if (GlobalUIController.Coordinated && !textBoxAndText.activeInHierarchy)
        {
            if (GlobalUIController.Instance.CanConfirm(this))
                coordinatedChoices?.Update();
            return;
        }

        if (GlobalUIController.Coordinated
            ? GlobalUIController.Instance.CanConfirm(this) && GlobalUIController.ConfirmPressed()
            : Input.GetKeyDown(inputKey))
        {
            if (textBoxAndText.activeInHierarchy)
            {
                if (typing)
                {
                    //skips to the end of the sentence
                    typing = false;
                    nextSentence();
                }
                else if (!typing)
                {
                    //goes to the next sentence
                    nextSentenceSkip();
                }
            }
            }

        }
}
