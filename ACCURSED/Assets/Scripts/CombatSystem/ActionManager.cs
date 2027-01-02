using System;
using System.Security.Claims;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Rendering.DebugUI;

public class ActionManager : MonoBehaviour
{
    public Action OnEndAction;

    protected ActionQueuer actionQueuer;
    protected CharacterData cData;
    protected CharacterMovementNew cMove;
    protected CharacterAnimatorNew cAnimator;

    protected float windTimer;
    protected float stunTimer = 0;
    protected float stunCancelTimer = 0;

    [Header("Attack Refs")]
    //[SerializeField] protected Transform attackRotator;
    [SerializeField] protected LayerMask targetHurtboxLayer;
    [Header("Stunning")]
    [SerializeField] protected float afterStunGetUpDuration;

    protected virtual void Awake() {
        actionQueuer = GetComponent<ActionQueuer>();
        cData = GetComponent<CharacterData>();
        cMove = GetComponent<CharacterMovementNew>();
        cAnimator = GetComponent<CharacterAnimatorNew>();

        actionQueuer.OnActionQueued += GetNextAction;
        cAnimator.OnActionFinished += EndAction;
    }

    protected virtual void Update() {
        UpdateWind();
        UpdateStunTimer();
    }

    #region action management
    private void UpdateWind() {
        if (windTimer > 0) {
            windTimer -= Time.deltaTime;
            if (windTimer < 0 || cData.currentAction.skipWind) {
                windTimer = 0;
                EndWind();
            }
        }
    }

    // gets the next action from the queue and performs it
    private void GetNextAction() {
        GetNextAction(null);
    }
    // overload for chaining actions
    protected virtual void GetNextAction(ActionSO previousAction) {
        if (!cData.isIdle)
            return;

        cData.currentAction = actionQueuer.GetNextAction();
        if (cData.currentAction != null) {
            if(previousAction!= null)
                cData.currentAction.actionSO = cData.currentAction.actionSO.GetChainedAction(previousAction);
            PerformAction();
        }
    }

    //play an action instantly, without queuing it. interrupts any current action.
    public void PlayActionInstantly(ActionSO actionSO, ActionInstance.FunctionCall finishFunc = null, ActionInstance.FunctionCall startFunc = null) {
        if (cData.actionState is ActionState.Stunned or ActionState.StunnedCancellable)
            return;

        InterruptCurrentAction();

        cData.currentAction = new ActionInstance(actionSO, Time.time, finishFunc);
        startFunc?.Invoke();
        PerformAction();
    }

    protected void PerformAction() {
        cData.currentAction.onStart?.Invoke();

        //some actions, like dashing, can change directions mid action chain. though this does not yet work with mouse directions
        if (cData.currentAction.actionSO.allowDirectionUpdate) {
            DirectionUpdate();
        }

        cData.currentAction.loaded = true;
        cData.currentAction.loadTime = Time.time;

        AttackData attackData = cData.currentAction.actionSO.attackData;
        if (attackData.useAutoAim) {
            //retarget direction based on autoaim results
            Vector2 targetDirection;
            if(CalculateAutoAim(attackData, out targetDirection)) {
                cData.SetFacingDirection(targetDirection);
            }
        }
        cData.characterRef.hitBox.SetAttackData(cData, cData.currentAction.actionSO);
        //attackRotator.up = -cData.facingDirection; //updates the orientation of the hitbox. might want to change how this works in the future.

        SetUpWinding();
        
        //starts the action animation. windAnimationState should be renamed to just actionAnimation, but i dont feel like renaming all the SOs rn.
        cAnimator.SetAnimationState(cData.currentAction.actionSO.windAnimationState);
        cData.actionState = ActionState.Acting;
    }

    protected virtual void DirectionUpdate() {
        cData.UpdateCurrDirection();
        cData.UpdateFacingDirection();
    }

    private void EndAction() {
        cData.currentAction.finishTime = Time.time;
        cData.currentAction.onFinish?.Invoke();

        cData.actionState = ActionState.Idle;

        OnEndAction?.Invoke();

        GetNextAction(cData.currentAction.actionSO);
    }

    // sets up the wind timer and animation state. if the action does not use wind, immediately call the endwind function.
    private void SetUpWinding() {
        bool winding = cData.currentAction.actionSO.useWind && !cData.currentAction.skipWind;
        cAnimator.SetWind(winding);
        if (winding && cData.currentAction.actionSO.windDuration>0) {
            windTimer = cData.currentAction.actionSO.windDuration;
        } else {
            EndWind();
        }
    }

    protected virtual void EndWind() {
        cAnimator.SetWind(false);
        //triggers action's special functions after winding is complete. mostly here for legacy reasons, new action events should use ActionEventTrigger instead
        cData.currentAction.actionSO.GeneralActionTrigger(ref cData.characterRef);
    }


    //Auto aim works by casting a box in the two directions most aligned with the current direction. if a target is found, the facing direction is updated to that direction.
    //the box cast information are arbitrary data inside the AttackData that would need to be kept updated to align with actual hitbox size
    protected bool CalculateAutoAim(AttackData attackData, out Vector2 targetDirection) {
        Vector2 origin = (Vector2)transform.position + cData.currDirection.normalized * attackData.stepAmount;

        Vector2[] orthogonals = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };
        Vector2 currDir = cData.currDirection.normalized;

        Array.Sort(orthogonals, (a, b) =>
            Vector2.Dot(currDir, b).CompareTo(Vector2.Dot(currDir, a))
        );

        float length = attackData.attackLength;
        float width = attackData.attackWidth;

        for (int i = 0; i < 2; i++) {
            Vector2 dir = orthogonals[i];
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            RaycastHit2D hit = Physics2D.BoxCast(
                origin,
                new Vector2(width, length),
                angle,
                dir,
                length,
                targetHurtboxLayer
            );
            if (hit.collider != null) {
                targetDirection = dir;
                return true;
            }
        }
        targetDirection = orthogonals[0];
        return false;
    }
    #endregion

    #region Stunning
    //gets stunned when hit, called by hurtbox
    public void Stun(float stunDuration, float timeBeforeCancellable) {
        if (stunDuration <= 0) return;


        cData.actionState = ActionState.Stunned;
        cAnimator.SetStunned(true);//for stun animations

        InterruptCurrentAction();

        //sets up the stun timers. stunCancel is used for dashing which lets player cancel out of a stun
        if (stunTimer < stunDuration)
            stunTimer = stunDuration;
        stunCancelTimer = Mathf.Min( stunDuration, timeBeforeCancellable);

        if (stunCancelTimer <= 0) {
            cData.actionState = ActionState.StunnedCancellable;
        }
    }

    public void InterruptCurrentAction() {
        actionQueuer.ClearActions();
        OnEndAction?.Invoke();

        cData.characterRef.hitBox.gameObject.SetActive(false);

        windTimer = 0;

        if (cData.currentAction != null) {
            cData.currentAction.interrupted = true;
            cData.currentAction = null;
        }
    }

    protected virtual void UpdateStunTimer() {
        if (stunCancelTimer > 0) {
            if (cData.actionState == ActionState.Stunned) {
                stunCancelTimer -= Time.deltaTime;
                if (stunCancelTimer <= 0) {
                    stunCancelTimer = 0;
                    cData.actionState = ActionState.StunnedCancellable;
                }
            } else {
                stunCancelTimer = 0;
            }
        }

        if (stunTimer > 0 || (cData.actionState is ActionState.Stunned or ActionState.StunnedCancellable)) {
            stunTimer -= Time.deltaTime;
            if (stunTimer <= 0) {
                stunTimer = 0;
                cAnimator.SetStunned(false);
                Invoke("SetIdle", afterStunGetUpDuration);
            }
        }
    }

    private void SetIdle()
    {
        cData.actionState = ActionState.Idle;
    }
    #endregion

    #region Attack connection

    public virtual void ConnectAttack(Vector3 hitLocation, params GameObject[] otherEntities) {
        cData.currentAction.actionSO.ConnectAttack(ref cData.characterRef, hitLocation, otherEntities);
    }

    #endregion

    public void Launch(Vector2 moveInput, float launchForce, bool resetVel) {
        cMove.Knockback(moveInput, launchForce, resetVel);
    }

    private void OnDrawGizmosSelected() {//visualization for autoAiming
        if (cData == null || cData.currentAction == null || cData.currentAction.actionSO == null)
            return;

        AttackData attackData = cData.currentAction.actionSO.attackData;
        if (attackData == null)
            return;

        Vector2 origin = (Vector2)transform.position + cData.currDirection.normalized * attackData.stepAmount;
        Vector2[] orthogonals = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };
        Vector2 currDir = cData.currDirection.normalized;

        Array.Sort(orthogonals, (a, b) =>
            Vector2.Dot(currDir, b).CompareTo(Vector2.Dot(currDir, a))
        );

        float length = attackData.attackLength;
        float width = attackData.attackWidth;

        // Draw for the two most aligned directions
        for (int i = 0; i < 2; i++) {
            Vector2 dir = orthogonals[i];
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;

            Vector2 boxCenter = origin + dir.normalized * (length / 2f);

            Matrix4x4 oldMatrix = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(boxCenter, Quaternion.Euler(0, 0, angle), Vector3.one);

            Gizmos.color = (i == 0) ? Color.cyan : Color.magenta;
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(width, length, 0.01f));

            Gizmos.matrix = oldMatrix;
        }
    }


}
