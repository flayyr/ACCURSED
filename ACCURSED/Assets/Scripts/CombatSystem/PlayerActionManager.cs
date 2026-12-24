using System.Security.Claims;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerActionManager : ActionManager
{
    [SerializeField] SpriteRenderer spriteRenderer;
    [SerializeField] float timeBetweenIntensiveActions = 2f;

    PlayerData pData;
    PlayerControllerNew pController;

    float intensiveActionTimer = 0f;

    protected override void Awake() {
        base.Awake();
        pData = GetComponent<PlayerData>();
        pController = GetComponent<PlayerControllerNew>();

        SceneManager.sceneLoaded += ResetSpriteOpacity;
    }

    protected override void Update() {
        base.Update();
        if (intensiveActionTimer > 0f)
            intensiveActionTimer -= Time.deltaTime;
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

        do
        {
            cData.currentAction = actionQueuer.GetNextAction();
        } while (cData.currentAction != null && cData.currentAction.actionSO.isIntensive && intensiveActionTimer > 0f);

        if(cData.currentAction != null && cData.currentAction.actionSO.isIntensive)
            intensiveActionTimer = timeBetweenIntensiveActions;

        if (cData.currentAction != null)
        {
            if (previousAction != null)
                cData.currentAction.actionSO = cData.currentAction.actionSO.GetChainedAction(previousAction);
            PerformAction();
        }
    }

    protected override void DirectionUpdate() {
        if (cData.currentAction.actionSO.useMouseDirection)
            pController.UpdateAimingDirection(true);
        else
            pData.SetAimDirectionToMovement();
        base.DirectionUpdate();

        Debug.Log(cData.currDirection);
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
