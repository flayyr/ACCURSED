using System.Collections;
using UnityEngine;

public class RitusEntranceStatueTriggerable : Triggerable
{
    [SerializeField] GameObject triggerCollider;
    [SerializeField] GameObject door;
    [SerializeField] float doorOpenDelay = 3f;
    [Space]
    [SerializeField] string saveRef = "RitusEntranceStatueTriggered";
    [SerializeField] string playState;
    [SerializeField] string endState;

    Animator animator;

    bool startAtEnd = false;

    private void Start()
    {
        animator = GetComponent<Animator>();

        if (SavesManager.Instance.TryLoadData(saveRef, out bool triggered))
        {
            if (triggered)
            {
                startAtEnd = true;//for some reason the animator doesn't update during start so i have to do this in update
                triggerCollider.SetActive(false);
                OpenDoor();
            }
        }
    }

    private void Update()
    {
        if(startAtEnd)
        {
            animator.Play(endState);
            startAtEnd = false;
        }
    }

    public override void Trigger(bool activate)
    {
        SavesManager.Instance.AddData(saveRef, true);
        base.Trigger(activate);
        triggerCollider.SetActive(false);
        animator.Play(playState);
        Invoke("OpenDoor", doorOpenDelay);
    }

    void OpenDoor()
    {
        door.SetActive(false);
    }
}
