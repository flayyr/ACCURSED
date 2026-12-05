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

    private void Awake()
    {
        animator = GetComponent<Animator>();

        if (SavesManager.Instance.TryLoadData(saveRef, out bool triggered))
        {
            if (triggered)
            {
                animator.Play(endState);
                triggerCollider.SetActive(false);
                OpenDoor();
            }
        }
    }

    public override void Trigger(bool activate)
    {
        base.Trigger(activate);
        triggerCollider.SetActive(false);
        animator.Play(playState);
        SavesManager.Instance.AddData(saveRef, true);
        Invoke("OpenDoor", doorOpenDelay);
    }

    void OpenDoor()
    {
        door.SetActive(false);
    }
}
