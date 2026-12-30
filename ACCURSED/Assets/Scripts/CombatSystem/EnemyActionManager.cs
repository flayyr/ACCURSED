using UnityEngine;

public class EnemyActionManager : ActionManager
{
    protected float staggerTimer = 0;
    EnemyControllerNew eController;

    protected override void Awake() {
        base.Awake();
        eController = GetComponent<EnemyControllerNew>();
    }


    protected override void DirectionUpdate() {
        eController.UpdateAimDirection();
        base.DirectionUpdate();
    }

    protected override void UpdateStunTimer()
    {
        base.UpdateStunTimer();

        if (staggerTimer > 0)
        {
            staggerTimer -= Time.deltaTime;
            if (staggerTimer <= 0)
            {
                staggerTimer = 0;
                cAnimator.SetStagger(false);

                if(stunTimer <= 0)
                    cData.actionState = ActionState.Idle;
            }
        }
    }

    //stagger works the same way as stun for now, but with different animations and duration
    public void Stagger(float staggerValue)
    {
        if (staggerValue <= 0) return;

        if (cData is EnemyData enemyData)
        {
            if (enemyData.AddStagger(staggerValue))
            {
                if (enemyData.staggerDuration <= 0) return;

                cData.actionState = ActionState.Stunned;
                cAnimator.SetStagger(true);//for stagger animations

                InterruptCurrentAction();

                staggerTimer = enemyData.staggerDuration;
                stunTimer = Mathf.Max(staggerTimer, stunTimer);
            }
        }
    }
}
