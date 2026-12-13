using System;
using System.Collections.Generic;
using UnityEngine;


public class QuestVarHolder : MonoBehaviour
{

    public static QuestVarHolder instance;

    //fill this in with whatever variables you needd for quest
    // a variable for before the quest has started, a variable for when the quest is in progress, and a variable for after the quest is done

    //public string[] varNames;

    //public bool[] trueOrFalseBools;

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

        //Dictionary<bool, QuestVarHolder> questbools = new Dictionary<bool, QuestVarHolder>();
        DontDestroyOnLoad(gameObject);

        #region altar variables

        questBools.Add("NPC_incel_talkedToAnsele", false);

        #endregion

        #region vita variables

        //general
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

    }

    private void Start()
    {
        //questBools.Add("tempQuest", false);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.U))
            questBools["boss_RECKONERdefeat"] = true;
        if (Input.GetKeyDown(KeyCode.I))
            questBools["boss_COTSdefeat"] = true;

    }

}
