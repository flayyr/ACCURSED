using UnityEngine;

public class StartMenuCharacterTriggerable : Triggerable
{
    [SerializeField] string playState;

    Animator animator;

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    public override void Trigger(bool activate)
    {
        base.Trigger(activate);
        animator.Play(playState);

    }
}
