using UnityEngine;
using SaintsField.Playa;
using SaintsField;
using System.Security.Claims;
using System;

[Obsolete]
public class MirrorKnightController : DEPRECATED_EnemyController
{
    //public enum ShieldState { Up=0, Down, Raising, Lowering }

    //[LayoutStart("Mirror Knight", ELayout.FoldoutBox)]
    //[SerializeField] HurtBox hurtBox;
    //[SerializeField] float shieldRaiseRange;
    //[SerializeField] float shieldDownRange;
    //[SerializeField][ReadOnly] ShieldState shieldState;
    //[SerializeField] ActionSO shieldUpAction;
    //[SerializeField] ActionSO shieldDownAction;

    //ActionInstance currShieldAction;


    //protected override void Start() {
    //    base.Start();
    //    SetShieldState(ShieldState.Down);
    //}

    //protected override void PursuingUpdate() {
    //    if (playerTransform == null) return;

    //    // Aim movementInput at the player so attacks step/face the right way,
    //    // even on frames where we hold position.
    //    Vector2 toPlayer = ((Vector2)playerTransform.position - (Vector2)transform.position);
    //    float distToPlayer = toPlayer.magnitude;
    //    toPlayer = toPlayer.normalized;

    //    if (cManager.GetCombatState() is ActionState.Stunned or ActionState.StunnedCancellable) {
    //        SetShieldState(ShieldState.Down);
    //        return;
    //    }
        
    //    HandleShield(distToPlayer);

    //    cManager.SetWalkInput(shieldState is not ShieldState.Down);

    //    if (distToPlayer <= attackRange) {
    //        bool wasIdle = false;
    //        // In range: face the player, hold position, and start a combo if idle.
    //        if (cManager.GetCombatState() is ActionState.Idle) {
    //            cManager.MoveInput(toPlayer);
    //            wasIdle = true;
    //        }

    //        enemyAttacker.CueAttack(canChangeDirMidCombo || !wasIdle);//does not continue combo if we were idle, unless we can changeDirMidCombo
    //    } else {
    //        // Out of range: only break off if we aren't mid-combo, then close the gap.
    //        if (cManager.GetCombatState() is ActionState.Idle) {
    //            HandleMovement();
    //            SetTargetPosition(playerTransform.position);
    //        }
    //    }
    //}

    //void HandleShield(float distToPlayer) {
    //    if (distToPlayer <= shieldRaiseRange) {
    //        //RAISE SHIELD
    //        if (shieldState is ShieldState.Down) {
    //            SetShieldState(ShieldState.Raising);
    //            currShieldAction = actionQueuer.QueueAction(shieldUpAction, RaiseShield);
    //        } else if (shieldState == ShieldState.Raising) {
    //            if (!currShieldAction.interrupted) {
    //                //keep updating action instance while raising
    //                currShieldAction.UpdateQueueTime();
    //            } else {
    //                //shieldAction was interrupted, so drop the shield back down
    //                SetShieldState(ShieldState.Down);
    //            }
    //        }
    //    } else if (distToPlayer >= shieldDownRange) {
    //        //LOWER SHIELD
    //        if (shieldState is ShieldState.Up) {
    //            SetShieldState(ShieldState.Lowering);
    //            currShieldAction = actionQueuer.QueueAction(shieldDownAction, LowerShield);
    //        } else if (shieldState == ShieldState.Lowering) {
    //            if (!currShieldAction.interrupted) {
    //                currShieldAction.UpdateQueueTime();
    //            } else {
    //                //Drop the shield here even though lowering is interrupted
    //                //because I assume shield should be dropped when stunned
    //                SetShieldState(ShieldState.Down);
    //            }
    //        }
    //    }
    //}

    //void RaiseShield() {
    //    SetShieldState(ShieldState.Up); 
    //}
    //void LowerShield() {
    //    SetShieldState(ShieldState.Down);
    //}

    //void SetShieldState(ShieldState newState) {
    //    if (shieldState == newState) return;

    //    shieldState = newState;
    //    switch (shieldState) {
    //        case ShieldState.Up:
    //            hurtBox.Parry(float.MaxValue);
    //            currShieldAction = null;
    //            break;
    //        case ShieldState.Down:
    //            hurtBox.Parry(-1);
    //            currShieldAction = null;
    //            break;
    //        case ShieldState.Raising:
    //            break;
    //        case ShieldState.Lowering:
    //            break;
    //    }
    //}
}
