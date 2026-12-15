using System.Security.Claims;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerActionManager : ActionManager
{
    [SerializeField] SpriteRenderer spriteRenderer;

    PlayerData pData;

    protected override void Awake() {
        base.Awake();
        pData = GetComponent<PlayerData>();

        SceneManager.sceneLoaded += ResetSpriteOpacity;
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
