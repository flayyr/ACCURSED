using UnityEngine;

public class HealStatuePlayerDamager : MonoBehaviour
{
    [SerializeField]HitBox hitBox;

    AbilityTriggeredSwitch triggerSwitch;
    PlayerData playerData;

    bool activated = false;

    private void Awake() {
        triggerSwitch = GetComponent<AbilityTriggeredSwitch>();
        triggerSwitch.OnStateChanged += SetActivate;

        playerData = PersistentPlayer.playerDataInstance;
    }

    private void Update() {
        if(activated) 
            return;

        hitBox.gameObject.SetActive(playerData.currHP > 1);
    }

    private void SetActivate() {
        activated = triggerSwitch.IsActivated;
        if (activated) {
            hitBox.gameObject.SetActive(false);
            playerData.SetHealChargeMax();
        }
    }



}
