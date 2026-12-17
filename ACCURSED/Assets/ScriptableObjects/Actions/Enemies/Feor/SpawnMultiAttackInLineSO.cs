using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName = "SpawnMultiAttackInLineSO", menuName = "Actions/SpawnMultiAttackInLineSO")]
public class SpawnMultiAttackInLineSO : SpawnAttackSO
{
    [Header("Multi Attack Settings")]
    [SerializeField] private int nAttacks = 5;
    [SerializeField] private float distanceBeforeFirstAttack = 0.3f;
    [SerializeField] private float distanceBetweenAttacks = 0.3f;
    [SerializeField] private float delayBetweenAttacks = 0.1f;

    protected override void SpawnAttack(ref CharacterReference characterRef)
    {
        if (attackPrefab != null)
        {
            Vector3 originPosition = Vector3.zero;

            switch (spawnLocationType) {
                case SpawnLocation.SpriteRenderer:
                    originPosition = characterRef.hitBox.transform.position;
                    break;
                case SpawnLocation.HitBox:
                    originPosition = characterRef.spriteRenderer.transform.position;
                    break;
                case SpawnLocation.PlayerPos:
                    originPosition = PersistentPlayer.Instance.transform.position;
                    break;
            }

            characterRef.cData.StartCoroutine(SpawnAttackInLine(characterRef, originPosition));
        }
    }

    IEnumerator SpawnAttackInLine(CharacterReference characterRef, Vector3 originPosition) {
        Vector2 direction = characterRef.cData.facingDirection;

        for (int i = 0; i < nAttacks; i++) {
            float distance = distanceBeforeFirstAttack + i * distanceBetweenAttacks;

            SpawnedAttackInstance attackInstance = Instantiate(attackPrefab);

            if (UpdateAnimationDirection)
                attackInstance.SetAnimationDirection(characterRef.cData.facingDirection);

            attackInstance.transform.position = originPosition + (Vector3)(direction * distance);
            attackInstance.transform.position += (Vector3)spawnOffset;
            attackInstance.SetAttackData(characterRef.cData, this, ref characterRef.hurtBox, characterRef.vfxSpawner, animationDuration, overrideAction);

            yield return new WaitForSeconds(delayBetweenAttacks);
        }
    }
}
