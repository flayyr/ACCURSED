using System.Security.Claims;
using UnityEngine;

[CreateAssetMenu(fileName = "IFrameAction", menuName = "Actions/IFrameAction")]
public class IFrameAction : ActionSO
{
    [Header("Invincible Frames")]
    [SerializeField] public float invincibleDuration = 0.5f;

    public override void ActionEventCall(ref CharacterReference characterRef, int key) {
        base.ActionEventCall(ref characterRef, key);
        if (key == 1) {
            characterRef.hurtBox.InvincibleForSeconds(invincibleDuration);
        }
    }
}
