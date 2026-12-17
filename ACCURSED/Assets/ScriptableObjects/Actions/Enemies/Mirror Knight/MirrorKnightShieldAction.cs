using UnityEngine;

[CreateAssetMenu(fileName = "MirrorKnightShieldAction", menuName = "Actions/MirrorKnightShieldAction")]
public class MirrorKnightShieldAction : ActionSO
{
    public override void ActionEventCall(ref CharacterReference characterRef, int key) {
        base.ActionEventCall(ref characterRef, key);

    }
}
