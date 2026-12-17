using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName = "SpawnMultiAttackInRadiusSO", menuName = "Actions/SpawnMultiAttackInRadiusSO")]
public class SpawnMultiAttackInRadiusSO : SpawnAttackSO
{
    [Header("Multi Projectile Settings")]
    [SerializeField] private int nAttacks = 5;
    [SerializeField] private float maxSpawnRange = 10f;
    [SerializeField] private float nearTargetFrequencyPower = 1.5f;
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

            Vector2 facingDirection = characterRef.cData.facingDirection;

            characterRef.cData.StartCoroutine( SummonInRadius(characterRef,facingDirection, originPosition));
        }
    }

    IEnumerator SummonInRadius(CharacterReference characterRef,Vector2 facingDirection, Vector3 originPosition) {
        for (int i = 0; i < nAttacks; i++) {
            Vector2 randomDir = Quaternion.Euler(0, 0, Random.Range(0f, 360f)) * Vector2.right;
            float randomDistance = Mathf.Pow(Random.Range(0f, 1f), nearTargetFrequencyPower) * maxSpawnRange;


            SpawnedAttackInstance attackInstance = Instantiate(attackPrefab);

            if (UpdateAnimationDirection)
                attackInstance.SetAnimationDirection(facingDirection);

            attackInstance.transform.position = originPosition + (Vector3)(randomDir * randomDistance);

            attackInstance.transform.position += (Vector3)spawnOffset;

            attackInstance.SetAttackData(characterRef.cData, this, ref characterRef.hurtBox, characterRef.vfxSpawner, animationDuration, overrideAction);

            yield return new WaitForSeconds(delayBetweenAttacks);
        }
    }
}
