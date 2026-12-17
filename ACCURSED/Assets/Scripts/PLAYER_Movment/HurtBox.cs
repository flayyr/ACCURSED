using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using FMODUnity;
using static UnityEngine.Rendering.DebugUI;

public class HurtBox : MonoBehaviour
{
    [Header("Modifiers")]
    [SerializeField] LayerMask lm_hitbox;
    [SerializeField] LayerMask lm_buffSource;
    [SerializeField] public BuffTarget buffHurtboxType;

    [Space]
    [SerializeField] float afterHurtInvincibleDuration = 0.2f;
    [SerializeField] float durationUntilDodgeCancellable = 0.5f;

    [SerializeField] List<GameObject> personalHurtBoxes = new List<GameObject>();
    [SerializeField] List<GameObject> personalHitBoxes = new List<GameObject>();

    [Header("Hit Effects")]
    [SerializeField] EventReference hitSFX;

    CharacterStatistics cStatistics;
    CharacterManager cManager;
    Collider2D myCollider;

    CharacterData cData;
    ActionManager cActionManager;

    [SerializeField] bool invincible = false;
    bool parrying = false;
    Coroutine parryCoroutine;

    Coroutine invincibilityCoroutine;

    float defenseModifier = 1;

    void Start()
    {
        cStatistics = GetComponentInParent<CharacterStatistics>();
        cManager = GetComponentInParent<CharacterManager>();
        myCollider = GetComponent<Collider2D>();

        cData = GetComponentInParent<CharacterData>();
        cActionManager = GetComponentInParent<ActionManager>();
    }

    private void OnEnable()
    {
        invincible = false;
    }

    private void OnTriggerStay2D(Collider2D collision) {
        if (!invincible) {
            HitBox hitBox = null;
            if ((lm_hitbox & 1 << collision.gameObject.layer) == 1 << collision.gameObject.layer && !personalHitBoxes.Contains(collision.gameObject)) {
                hitBox = collision.gameObject.GetComponent<HitBox>();
                if(hitBox.GetAttackData().continuousAttack)
                    HurtByHitbox(hitBox);
            }

            if ((hitBox != null || collision.gameObject.TryGetComponent<HitBox>(out hitBox))
                && !personalHitBoxes.Contains(collision.gameObject)) {
                if (hitBox.GetAttackData().continuousAttack)
                    ReceiveBuff(hitBox);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        HitBox hitBox = null;
        if ((lm_hitbox & 1 << collision.gameObject.layer) == 1 << collision.gameObject.layer && !personalHitBoxes.Contains(collision.gameObject))
        {
            hitBox = collision.gameObject.GetComponent<HitBox>();
            HurtByHitbox(hitBox);
        }

        if ((hitBox!=null || collision.gameObject.TryGetComponent<HitBox>(out hitBox))
            && !personalHitBoxes.Contains(collision.gameObject)) {
            //hitBox = collision.gameObject.GetComponent<HitBox>();
            ReceiveBuff(hitBox);
        }
    }

    protected virtual void HurtByHitbox(HitBox hitBox) {
        // Identify Hitbox
        Vector2 direction = hitBox.FindGlobalDirection(transform).normalized;

        if (hitBox.originObject != transform.root.gameObject) {
            float hitAlignment = Vector2.Dot(cData.facingDirection, direction) * .5f + .5f;//between 0 and 1, 0 is full accurate
            AttackData attackData = hitBox.GetAttackData();

            //point on my collider closest to the hitbox, used as the hit/parry vfx position
            Vector2 hitPoint = myCollider.ClosestPoint(hitBox.transform.position);

            if (parrying && hitAlignment <= attackData.parryLeniency) {
                hitBox.Parried();

                //midpoint between me and the attacker, used as the parry vfx position
                Vector2 parryPoint = (transform.root.position + hitBox.originObject.transform.position) * .5f;
                if(cManager != null)
                    cManager.ParrySuccess(parryPoint, hitBox.originObject);//spawns my parry action's hit vfx

                if (cActionManager != null) {
                    cActionManager.ConnectAttack(transform.position);
                }

                //Debug.Log("successful parry, accuracy: " + (1f - hitAlignment));
                //Debug.Log("hitBoxDir: " + direction + " my dir: " + facingDirection + " accuracy: " + (1f - hitAlignment));
            } else if (!invincible) {
                InvincibleForSeconds(afterHurtInvincibleDuration);
                // Use Hitbox info to affect me
                if(cActionManager != null) {
                    cActionManager.Stun(attackData.stunDuration, durationUntilDodgeCancellable);
                    if(cActionManager is EnemyActionManager eActionManager)
                        eActionManager.Stagger(attackData.staggerAmount);

                    cActionManager.Launch(direction, attackData.knockbackPower, true);
                }

                if (cStatistics != null)
                    cStatistics.UpdateHealth(-(attackData.attackDamage / defenseModifier));
                if(cData != null)
                    cData.UpdateHealth(-(attackData.attackDamage / defenseModifier));   

                hitBox.Hit(this, hitPoint, transform.root.gameObject);

                //play hurt sfx
                if(!hitSFX.IsNull)
                    AudioManager.instance.PlayOneShot(hitSFX, cData.transform.position);
            }
        }
    }

    protected virtual void ReceiveBuff(HitBox hitBox) {
        BuffData[] buffDataList = hitBox.GetBuffs(this);
        if (buffDataList != null) {
            if(cData != null)
                cData.AddBuff(buffDataList);
        }
    }

    public void Parry(float parryTime)
    {
        if (parryCoroutine != null)
            StopCoroutine(parryCoroutine);
        if (parryTime < 0) {
            parrying = false;
            return;
        }

        parryCoroutine = StartCoroutine(ParryTimer(parryTime));
    }

    public void AddPersonalHitBox(GameObject hitbox) {
        personalHitBoxes.RemoveAll(item => item == null);
        personalHitBoxes.Add(hitbox);
    }

    public void InvincibleForSeconds(float seconds)
    {
        if (invincibilityCoroutine != null) {
            StopCoroutine(invincibilityCoroutine);
        }
        invincibilityCoroutine = StartCoroutine(InvisibilityTime(seconds));
    }

    IEnumerator InvisibilityTime(float duration)
    {
        invincible = true;
        yield return new WaitForSeconds(duration);
        invincible = false;
    }

    IEnumerator ParryTimer(float duration)
    {
        parrying = true;
        yield return new WaitForSeconds(duration);
        parrying = false;
    }

    public void SetDefenseModifier(float defenseModifier) { this.defenseModifier = defenseModifier; }
}
