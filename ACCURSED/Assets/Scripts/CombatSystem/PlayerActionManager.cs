using UnityEngine;

public class PlayerActionManager : ActionManager
{
    PlayerData pData;

    protected override void Awake() {
        base.Awake();
        pData = GetComponent<PlayerData>();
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
}
