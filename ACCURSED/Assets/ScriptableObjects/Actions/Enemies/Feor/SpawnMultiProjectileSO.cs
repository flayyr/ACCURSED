using UnityEngine;

[CreateAssetMenu(fileName = "SpawnMultiProjectileSO", menuName = "Actions/SpawnMultiProjectileSO")]
public class SpawnMultiProjectileSO : SpawnAttackSO
{
    [Header("Multi Projectile Settings")]
    [SerializeField] private int nProjectiles = 5;
    [SerializeField] private float projectileSpeed;
    [SerializeField] private float projectileLifeTime;
    [SerializeField] private float spreadAngle = 90f;

    //public override void GeneralActionTrigger(ref CharacterReference characterRef )
    //{
    //    base.GeneralActionTrigger(ref characterRef);

    //}

    //public override void ActionEventCall(ref CharacterReference characterRef, int key)
    //{
    //    base.ActionEventCall(ref characterRef, key);
    //}

    protected override void SpawnAttack(ref CharacterReference characterRef)
    {
        if (attackPrefab != null)
        {
            Vector2 baseDirection = characterRef.cData.facingDirection;
            float baseAngle = Mathf.Atan2(baseDirection.y, baseDirection.x) * Mathf.Rad2Deg;
            float angleOffset = spreadAngle / (nProjectiles + 1);

            for (int i=0; i < nProjectiles; i++) {
                float angle = baseAngle - spreadAngle/2 + angleOffset * (i + 1);
                Vector2 direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)).normalized;
                SpawnProjectile(ref characterRef, direction);
            }
        }
    }

    private void SpawnProjectile(ref CharacterReference characterRef, Vector2 direction) {
        SpawnedAttackInstance attackInstance = Instantiate(attackPrefab);

        switch (spawnLocationType) {
            case SpawnLocation.SpriteRenderer:
                attackInstance.transform.position = characterRef.hitBox.transform.position;
                break;
            case SpawnLocation.HitBox:
                attackInstance.transform.position = characterRef.spriteRenderer.transform.position;
                break;
            case SpawnLocation.PlayerPos:
                attackInstance.transform.position = PersistentPlayer.Instance.transform.position;
                break;
        }

        if (UpdateAnimationDirection)
            attackInstance.SetAnimationDirection(characterRef.cData.facingDirection);

        attackInstance.transform.position += (Vector3)spawnOffset;

        attackInstance.SetAttackData(characterRef.cData, this, ref characterRef.hurtBox, characterRef.vfxSpawner, animationDuration, overrideAction);



        Projectile projectile = attackInstance.GetComponent<Projectile>();
        if (projectile != null) {
            projectile.Initialize(projectileSpeed, projectileLifeTime, direction, characterRef.cData, overrideAction);
        }
    }
}
