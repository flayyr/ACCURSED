using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static UnityEngine.Rendering.DebugUI;


public class QuestVarHolder : MonoBehaviour
{

    public static QuestVarHolder instance;

    //fill this in with whatever variables you needd for quest
    // a variable for before the quest has started, a variable for when the quest is in progress, and a variable for after the quest is done

    //public string[] varNames;

    //public bool[] trueOrFalseBools;

    private bool defined;

    public Dictionary<string, bool> questBools = new Dictionary<string, bool>();

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }

        /*
        if (SavesManager.Instance.TryLoadData<bool>("dictionary values added", out bool temp))
            defined = temp;
        */

        //Dictionary<bool, QuestVarHolder> questbools = new Dictionary<bool, QuestVarHolder>();
        DontDestroyOnLoad(gameObject);

        #region altar variables

        questBools.Add("NPC_incel_talkedToAnsele", false);

        #endregion

        #region vita variables

        //general
        questBools.Add("demo", true);

        questBools.Add("boss_COTSfight", false);

        questBools.Add("boss_COTSdefeat", false);

        questBools.Add("boss_RECKONERdefeat", false);

        //young beggar
        questBools.Add("overworld_shroudedGateOpen", false);

        //mother
        questBools.Add("NPC_mother_graveyard", false);

        questBools.Add("NPC_mother_reload", false);

        questBools.Add("NPC_mother_suggestedAnotherSpot", false);

        //fractured knight
        //make this better later, no triggers for this for now
        questBools.Add("NPC_fracture_1", false);

        questBools.Add("NPC_fracture_2", false);

        //rimelight merchant
        questBools.Add("NPC_rimelight_takenEye", false);

        //contented woman
        questBools.Add("NPC_content_presentedEye", false);

        questBools.Add("NPC_content_sightGone", false);

        questBools.Add("NPC_content_move", false);
        #endregion

        assignValues();
        updateDictionary();
    }

    private void Start()
    {
        //assignValues();
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        //assignValues();
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        //assignValuesPostUpdate();
        //assignValues();
        //assignValuesPostUpdate();
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {

    }

    //assign the initial values to save state values
    public void assignValues()
    {
        foreach (var (key, value) in questBools.ToList())
        {
            if (!SavesManager.Instance.TryLoadData<bool>(key, out bool temp))
            {
                SavesManager.Instance.AddData<bool>(key, value);
            }
        }

    }

    //goes back through the SAVE STATE variables and corrects them to be same as DICTIONARY values
    public void updateSaveState()
    {
        #region vita stuff

        //if (questBools["NPC_rimelight_takenEye"])
        {
           // questBools["boss_COTSfight"] = true;
        }

        #endregion

        foreach (var (key, value) in questBools.ToList())
        {
            if (SavesManager.Instance.TryLoadData<bool>(key, out bool temp))
            {
                SavesManager.Instance.AddData<bool>(key, value);
            }
        }
    }

    //goes back through the DICTIONARY variables and corrects them to be same as SAVE STATE values
    public void updateDictionary()
    {
        foreach (var (key, value) in questBools.ToList())
        {
            if (SavesManager.Instance.TryLoadData<bool>(key, out bool temp))
            {
                questBools[key] = temp;
            }
        }
    }

    //for future use, in case we need to scrape all bool values
    public void flushValues()
    {
        foreach (var (key, value) in questBools.ToList())
        {
            questBools[key] = false;
        }

        updateSaveState();
    }

    private void Update()
    {
        /*
        if (Input.GetKeyDown(KeyCode.U))
        {
            //questBools["NPC_incel_talkedToAnsele"] = true;
            questBools["boss_RECKONERdefeat"] = true;
            //assignValuesPostUpdate();
            updateSaveState();
        }
        if (Input.GetKeyDown(KeyCode.I))
        {
            //Debug.Log(questBools["NPC_incel_talkedToAnsele"]);
            //questBools["boss_COTSdefeat"] = true;
            Debug.Log("got the eye from merchant: " + questBools["NPC_rimelight_takenEye"]);
            Debug.Log("got the eye from other guy: " + questBools["boss_RECKONERdefeat"]);
            Debug.Log("can fight cots?: " + questBools["boss_COTSfight"]);
        }
        if (Input.GetKeyDown(KeyCode.O))
        {
            updateSaveState();
        }
        */
        
    }

}
