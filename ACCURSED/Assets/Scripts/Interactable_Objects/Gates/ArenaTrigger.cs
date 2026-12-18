using UnityEngine;

public class ArenaTrigger : MonoBehaviour
{
    [SerializeField] Triggerable gateTriggerable;
    [SerializeField] EnemyDeath bossEnemy;

    EnemyControllerNew eController;

    private void Awake() {
        bossEnemy.OnCharacterDead += OpenGate;
        bossEnemy.gameObject.GetComponent<EnemyControllerNew>().OnPursueStart += CloseGate;
    }

    private void OnDestroy() {
        bossEnemy.OnCharacterDead -= OpenGate;
    }

    private void OnTriggerEnter2D(Collider2D collision) {
        if(collision.gameObject.tag == "Player" && !bossEnemy.IsDead() && bossEnemy.isActiveAndEnabled) {
            gateTriggerable.Trigger(false);
        }
    }

    private void CloseGate() {
        gateTriggerable.Trigger(false);
    }

    private void OpenGate(CharacterDeath cDeath) {
        gateTriggerable.Trigger(true);
    }
}
