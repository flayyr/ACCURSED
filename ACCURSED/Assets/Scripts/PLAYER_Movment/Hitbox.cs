using MoreMountains.Feedbacks;
using System;
using UnityEngine;

public class HitBox : MonoBehaviour
{
    [Header("Modifiers")]
    [SerializeField] private Vector3 direction;
    [SerializeField] public Vector3 PostAnimDirection;
    [Header("Player Reference")]
    [SerializeField] private PlayerStatistics playerStats;
    [SerializeField] private PlayerData pData;
    [Header("Parried")]
    [SerializeField] private float parryStunDuration = 1f;
    [Header("Destroy on hit")]
    [SerializeField] bool destroyOnHit;

    [Header("VFX")]
    [Tooltip("Spawner for attack hit vfx, auto-found on a sibling if left empty")]
    [SerializeField] private VFXSpawner vfxSpawner;

    [HideInInspector] public GameObject originObject;

    CircleCollider2D c_cc;
    CharacterManager cManager;

    ActionManager cActionManager;
    CharacterData cData;

    [Header("Start Attack")]
    [SerializeField] ActionSO startingAttack;
    AttackData attackData;
    ActionSO action;//action is used for spawning VFX, but this will be removed after combat refactor

    private void Start()
    {
        c_cc = GetComponent<CircleCollider2D>();
        cManager = GetComponentInParent<CharacterManager>();
        cActionManager = GetComponentInParent<ActionManager>();
        cData = GetComponentInParent<CharacterData>();
        originObject = transform.root.gameObject;

        if (vfxSpawner == null && transform.parent != null)
            vfxSpawner = transform.parent.GetComponentInChildren<VFXSpawner>();

        if(startingAttack != null) {
            action = startingAttack;
            attackData = startingAttack.attackData;
        }
    }

    public Vector3 FindGlobalDirection(Transform targetTransform)
    {
        //if (direction == Vector3.zero)
        //{
        //    return (targetTransform.position - transform.position).normalized;
        //}
        //PostAnimDirection = transform.TransformDirection(direction);
        //return PostAnimDirection.normalized;

        if (cData == null) {
            return Vector3.zero;
        }

        switch(attackData.knockbackDirectionType) {
            case KnockBackDirectionType.FromAttackOrigin:
                return (targetTransform.position - transform.position).normalized;
            case KnockBackDirectionType.InheritAttackerAimDirection:
                return cData.currDirection.normalized;
            case KnockBackDirectionType.InheritAttackerFacingDirection:
                return cData.facingDirection.normalized;
            default:
                return Vector3.zero;
        }
    }

    public BuffData GetBuffs(HurtBox hurtbox) {
        if (attackData.buffData.type == BuffType.None) return null;
        if (hurtbox.buffHurtboxType != attackData.buffData.target) return null;
        return attackData.buffData;
    }

    //called by HurtBox when this hitbox lands, hitPoint is where it hit, victim is the character that got hit
    public void Hit(HurtBox hurtbox ,Vector3 hitLocation, GameObject victim)
    {
        //should probably put these in an inhereted child class for player hitbox instead
        if (playerStats != null)
        {
            playerStats.UpdateVitality(attackData.vitalityBuildUp);
            playerStats.UpdateRemembranceCharge(attackData.vitalityBuildUp);
        }
        if (pData != null) {
            pData.UpdateVitality(attackData.vitalityBuildUp);
            pData.UpdateRemembranceCharge(attackData.vitalityBuildUp);
        }

        //replace this by calling for vfx spawning inside the action: actionSO.AttackConnect()
        if (vfxSpawner != null)
            vfxSpawner.SpawnAttackHitVFX(action, hitLocation, victim);

        if (cActionManager != null)
            cActionManager.ConnectAttack(hitLocation);

        //for single instance attacks
        if (destroyOnHit) {
            Destroy(transform.root.gameObject);
        }
    }

    public void Parried()
    {
        if(cManager != null)
            cManager.Stun(parryStunDuration, 0f);
        if(cActionManager != null)
            cActionManager.Stun(parryStunDuration, 0f);

        if (destroyOnHit) {
            Destroy(transform.root.gameObject);
        }
    }

    //Refactor notes: this needs to be deprecated
    //called by my own HurtBox when it successfully parries, hitPoint is where the parry vfx goes, attacker is the character that got parried
    public void ParrySuccess(Vector3 hitPoint, GameObject attacker)
    {
        if (vfxSpawner != null)
            vfxSpawner.SpawnAttackHitVFX(action, hitPoint, attacker);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(transform.position, transform.position + direction);
        if (c_cc != null)
            Gizmos.DrawWireSphere(transform.position, c_cc.radius);
    }

    public void SetAttackData(AttackData attackData) { this.attackData = attackData; }
    public void SetAction(ActionSO action) { this.action = action; }
    public AttackData GetAttackData() { return attackData; }
    public ActionSO GetAction() { return action; }
    public void SetPlayerStats(PlayerStatistics playerStats) { this.playerStats = playerStats; }
    public void SetDirection(Vector2 direction) { this.direction = direction; }
    public void SetVFXSpawner(VFXSpawner vfxSpawner) { this.vfxSpawner = vfxSpawner; }
}
