using System.Collections.Generic;
using UnityEngine;


[CreateAssetMenu(fileName = "NewNPCDialogue", menuName = "NPC Dialogue")]
public class NPCDialogue : ScriptableObject
{
    //to be implemeneted later
    /*
    public string npcName;
    public Sprite npcPortrait;
    public AudioSourceOrWhatever npcTalkSound;
    */

    [Header("Insert dialogue here; press the plus arrow, \n each array spot is a line of dialogue.")]
    [TextArea(1, 100)]
    public string[] dialogueList;

    [Header("This should be at which point in the conversation \n the branches; count from 0")]
    public int branchNum;

    [Header("Switch this on if the conversation has branching \n options. If it doesn't, then leave it off.")]
    public bool branching;

    [Header("This holds all the branching dialogues.")]
    public List<NPCDialogue> branches;

    [Header("If you need a button to have a thing to say")]
    public string ButtonText;

    [HideInInspector]public AudioClip sound;

    [Header("tick this if this will need to summon a sidebar")]
    public bool sideBarOrNot;

    [Header("This should be at which point ni the conversation \n you want to summon a sidebar; count from 0")]
    public int summonSidebar;

    //[Header("tick this if the object switches a variable to true")]
    //public bool questSwitch;

    [Header("Name of variable this should flag (for quest)")]
    public string varName;

    [Header("flip this on if npc should die")]
    public bool kill;
    public string killAnimatorStateName;

    [Header("item id to check if a thing has")]
    public string itemCheckID;

    [Header("item id to give to player")]
    public string itemGiveID;

    [Header("check this box if the stuff in it needs to be randomized")]
    public bool randomize;

    [Header("put object in here that needs to be activated")]
    public string objectNameToActivate;

    [Header("god giveth money")]
    public int moneyGive;

    [Header("and god taketh away")]
    public int moneyTake;

}
