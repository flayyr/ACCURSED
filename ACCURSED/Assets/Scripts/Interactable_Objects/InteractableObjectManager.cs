using System;
using UnityEngine;

//attach this script to all interactable objects (aspects, chests, etc)
public class InteractableObjectManager : MonoBehaviour
{
    [SerializeField] private InteractableItemSO obj; // attach respective item.

    //[SerializeField] private GameObject player;
    [SerializeField] private string promptText;
    [Header("Triggerables")]
    [SerializeField] private Triggerable[] triggerables;

    protected bool isInsideTrigger;

    public static bool promptOpen = false;

    public Action OnPromptTriggered;

    void Awake()
    {
        OnPromptTriggered += TriggerTriggerables;
    }

    protected virtual void Update()
    {
        if (isInsideTrigger && !GlobalUIController.Instance.CheckIfOtherUIOpen() && !promptOpen)
        {
            OpenPrompt();
        }
    }

    protected virtual void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.tag == "Player")
            isInsideTrigger = true;
       
    }

    protected virtual void OnTriggerStay2D(Collider2D collision)
    {
        if (collision.gameObject.tag == "Player")
            isInsideTrigger = true;
    }

    protected virtual void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.gameObject.tag == "Player")
        {
            isInsideTrigger = false;
            promptOpen = false;
            ToolTipManager.Instance.ManuallyRemovePrompt();
        }
    }

    protected void OpenPrompt()
    {
        //Debug.Log("prompt appear");
        promptOpen = true;
        ToolTipManager.Instance.Prompt(promptText, obj, OnPromptTriggered);
    }


    protected void TriggerTriggerables()
    {
        foreach(Triggerable t in triggerables)
        {
            t.Trigger(true);
        }
    }

}
