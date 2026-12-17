using System.Collections.Generic;
using UnityEngine;

public class HitBox : MonoBehaviour
{
    [Header("Modifiers")]
    [SerializeField] private Vector3 direction;
    [SerializeField] public Vector3 PostAnimDirection;
    [Header("Player Reference")]
    [SerializeField] private PlayerData pData;
    [Header("Parried")]
    [SerializeField] private float parryStunDuration = 1f;
    [Header("Destroy on hit")]
    [SerializeField] bool destroyOnHit;

    [Header("VFX")]
    //[SerializeField] bool usePlayerVFXSpawner;
    [Tooltip("Spawner for attack hit vfx, auto-found on a sibling if left empty")]
    [SerializeField] private VFXSpawner vfxSpawner;

    [HideInInspector] public GameObject originObject;

    CircleCollider2D c_cc;
    CharacterManager cManager;

    ActionManager cActionManager;
    CharacterData cData;

    [Header("Start Attack")]
    [SerializeField] ActionSO startingAttack;
    //AttackData attackData;
    ActionSO action;

    private void Start()
    {
        c_cc = GetComponent<CircleCollider2D>();
        cManager = GetComponentInParent<CharacterManager>();
        cActionManager = GetComponentInParent<ActionManager>();
        if(cData==null)
            cData = GetComponentInParent<CharacterData>();
        originObject = transform.root.gameObject;

        //if (usePlayerVFXSpawner)
        //    vfxSpawner = PersistentPlayer.playerDataInstance.characterRef.vfxSpawner;

        if (vfxSpawner == null && transform.parent != null)
            vfxSpawner = transform.parent.GetComponentInChildren<VFXSpawner>();

        if(startingAttack != null) {
            action = startingAttack;
            //attackData = startingAttack.attackData;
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

        switch(action.attackData.knockbackDirectionType) {
            case KnockBackDirectionType.FromAttackerPosition:
                return (targetTransform.position - cData.transform.position).normalized;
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

    public BuffData[] GetBuffs(HurtBox hurtbox) {
        List<BuffData> buffList = new List<BuffData>();
        foreach (BuffData buff in action.attackData.buffDataList) {
            if (buff.type != BuffType.None && hurtbox.buffHurtboxType == buff.target) {
                buffList.Add(buff);
            }
        }

        return buffList.ToArray();
    }

    //called by HurtBox when this hitbox lands, hitPoint is where it hit, victim is the character that got hit
    public void Hit(HurtBox hurtbox ,Vector3 hitLocation, GameObject victim)
    {
        //should probably put these in an inherited child class for player hitbox instead
        if (pData != null) {
            pData.UpdateVitality(action.attackData.vitalityBuildUp);
            pData.UpdateRemembranceCharge(action.attackData.vitalityBuildUp);
            //no idea why cActionManager isnt being set in SetAttackData, but this fixes it for now
            cActionManager = pData.characterRef.cActionManager;
        }

        if (cActionManager != null) {
            cActionManager.ConnectAttack(hitLocation, victim);
        }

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

    public void SetAttackData(CharacterData cData, ActionSO attackAction, ActionSO overrideAction = null) {
        action = overrideAction!=null? overrideAction : attackAction;
        this.cData = cData;
        cActionManager = cData.characterRef.cActionManager;
        if (cData.GetType() == typeof(PlayerData)) {
            pData = (PlayerData)cData;
        }
    }


    public void SetAction(ActionSO action) { this.action = action; }
    public AttackData GetAttackData() { return action.attackData; }
    public ActionSO GetAction() { return action; }
    public void SetVFXSpawner(VFXSpawner vfxSpawner) { this.vfxSpawner = vfxSpawner; }
}
