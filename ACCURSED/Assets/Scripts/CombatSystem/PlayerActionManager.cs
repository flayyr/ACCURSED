using System.Collections.Generic;
using System.Security.Claims;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerActionManager : ActionManager
{
    [SerializeField] SpriteRenderer spriteRenderer;
    [SerializeField] float intensiveActionCooldownDuration = 2f;

    PlayerData pData;
    PlayerControllerNew pController;

    float intensiveActionTimer = 0f;
    Dictionary<ActionSO, int> intensiveActionUseCount;

    protected override void Awake() {
        base.Awake();
        pData = GetComponent<PlayerData>();
        pController = GetComponent<PlayerControllerNew>();

        SceneManager.sceneLoaded += ResetSpriteOpacity;

        intensiveActionUseCount = new Dictionary<ActionSO, int>();
    }

    protected override void Update() {
        base.Update();
        if (intensiveActionTimer > 0f &&
            (cData.currentAction == null || cData.currentAction.actionSO.intensityType == IntensityType.Rest) && !(cData.movementState is BaseMoveState.Sprint or BaseMoveState.SprintTransition)) //is resting
        {
            intensiveActionTimer -= Time.deltaTime;
            if (intensiveActionTimer <= 0f)
            {
                intensiveActionUseCount.Clear();
            }
        }
    }

    protected override void EndWind() {
        if (cData.currentAction.actionSO.GetType() == typeof(ChargeableActionSO)) {
            float chargeTime = Time.time - cData.currentAction.queueTime;
            ChargeableActionSO chargeableAction = (ChargeableActionSO)cData.currentAction.actionSO;
            if (chargeTime >= chargeableAction.chargeTime) {
                PlayActionInstantly(chargeableAction.chargedAction);
                return;
            }
        }
        base.EndWind();
        cData.currentAction.actionSO.PlayerActionTrigger(ref pData.playerRef);
    }

    protected override void GetNextAction(ActionSO previousAction)
    {
        if (!cData.isIdle)
            return;

        bool foundAction = false;
        do
        {
            cData.currentAction = actionQueuer.GetNextAction();

            if (cData.currentAction == null) return;

            if(cData.currentAction.actionSO.intensityType == IntensityType.Intensive)
            {
                ActionSO actionSO = cData.currentAction.actionSO;
                if (!intensiveActionUseCount.TryGetValue(actionSO, out int usesLeft)){
                    intensiveActionUseCount.Add(actionSO, actionSO.intensityMaxUses - 1);
                    foundAction = true;
                    intensiveActionTimer = intensiveActionCooldownDuration;
                }
                else if(usesLeft > 0) {
                    intensiveActionUseCount[actionSO]--;
                    foundAction = true;
                    intensiveActionTimer = intensiveActionCooldownDuration;
                }
            }
            else
            {
                foundAction = true;
            }

        } while (!foundAction);

        if (previousAction != null)
            cData.currentAction.actionSO = cData.currentAction.actionSO.GetChainedAction(previousAction);

        PerformAction();
    }

    protected override void DirectionUpdate() {
        if (cData.currentAction.actionSO.useMouseDirection)
            pController.UpdateAimingDirection(true);
        else
            pData.SetAimDirectionToMovement();
        base.DirectionUpdate();
    }

    public void SetSpriteOpacity(float opacity) {
        spriteRenderer.color = new Color(spriteRenderer.color.r, spriteRenderer.color.b, spriteRenderer.color.g, opacity);
    }
    public void ResetSpriteOpacity(Scene scene, LoadSceneMode mode) {
        SetSpriteOpacity(1);
    }

    public void OnStartRest() {
        pData.SetCurrDirection(Vector2.down);
        pData.SetControlEnabled( false);

        cAnimator.SetResting(true);
    }

    public void OnStopRest() {
        pData.SetControlEnabled(true);

        cAnimator.SetResting(false);
    }
}
