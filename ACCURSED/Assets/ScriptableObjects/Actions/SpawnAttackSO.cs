using UnityEngine;

[CreateAssetMenu(fileName = "SpawnAttackSO", menuName = "Actions/SpawnAttackSO")]
public class SpawnAttackSO : ActionSO
{
    [Header("Attack Spawning")]
    [SerializeField] protected bool spawnAfterWind = true;
    [SerializeField] protected SpawnedAttackInstance attackPrefab;
    [SerializeField] protected Vector2 spawnOffset;
    [SerializeField] protected SpawnLocation spawnLocationType;
    [SerializeField] protected bool UpdateAnimationDirection = false;
    [SerializeField] protected float animationDuration = 0f;
    [SerializeField] protected ActionSO overrideAction;

    public enum SpawnLocation { SpriteRenderer, HitBox, PlayerPos}

    public override void GeneralActionTrigger(ref CharacterReference characterRef )
    {
        base.GeneralActionTrigger(ref characterRef);
        if (spawnAfterWind)
        {
            SpawnAttack(ref characterRef);
        }
    }

    public override void ActionEventCall(ref CharacterReference characterRef, int key)
    {
        base.ActionEventCall(ref characterRef, key);
        if(!spawnAfterWind && key == 0)
        {
            SpawnAttack(ref characterRef);
        }
    }

    protected virtual void SpawnAttack(ref CharacterReference characterRef)
    {
        if (attackPrefab != null)
        {
            SpawnedAttackInstance attackInstance = Instantiate(attackPrefab);

            switch (spawnLocationType)
            {
                case SpawnLocation.SpriteRenderer:
                    attackInstance.transform.position = characterRef.spriteRenderer.transform.position;
                    break;
                case SpawnLocation.HitBox:
                    attackInstance.transform.position = characterRef.hitBox.transform.position;
                    break;
                case SpawnLocation.PlayerPos:
                    attackInstance.transform.position = PersistentPlayer.Instance.transform.position;
                    break;
            }

            if (UpdateAnimationDirection)
                attackInstance.SetAnimationDirection(characterRef.cData.facingDirection);

            attackInstance.transform.position += (Vector3)spawnOffset;

            attackInstance.SetAttackData(characterRef.cData, this, ref characterRef.hurtBox, characterRef.vfxSpawner, animationDuration, overrideAction);
        }
    }
}
