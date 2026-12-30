using MoreMountains.Feedbacks;
using System;
using UnityEngine;
using FMOD.Studio;
using FMODUnity;

public enum KnockBackDirectionType { FromAttackerPosition, FromAttackOrigin, InheritAttackerAimDirection, InheritAttackerFacingDirection }

[Serializable]
public class AttackData
{
    public float attackDamage = 1;
    public float knockbackPower;
    public KnockBackDirectionType knockbackDirectionType = KnockBackDirectionType.FromAttackerPosition;
    public float stunDuration;
    public float staggerAmount = 10;
    public float vitalityBuildUp = 1;
    public bool continuousAttack = false;
    [Range(-0.01f, 1)] public float parryLeniency = 0.5f;
    [Header("Auto Aim")]
    public bool useAutoAim = true;
    public float stepAmount;
    public float attackLength = 3;
    public float attackWidth = 1;

    [Header("Buffs")]
    public BuffData[] buffDataList;
}

[Serializable]
public struct ActionKeyValuePair {
    public ActionSO key;
    public ActionSO value;
}

[Serializable]
public class BuffData {
    public BuffType type;
    public BuffTarget target;
    public float amount;
    public float duration;
    public RepeatBuffValueResolveType repeatBuffResolveType;
}

public enum RepeatBuffValueResolveType { Latest, Oldest, Sum, Max, Min }

public enum BuffType { None, DefenseMultiplier, SpeedMultiplier, RimeflowerFreeze, ShieldUp }
public enum BuffTarget { Enemy, Player }
public enum IntensityType {Pause, Intensive, Rest }

[CreateAssetMenu(fileName = "ActionSO", menuName = "Actions/ActionSO")]
public class ActionSO : ScriptableObject
{
    [SerializeField] public string actionName;
    [SerializeField] public string windAnimationState;//will need to rename this to just actionState at some point, not done rn cus i dont want to reinput all the animation names just yet

    [Header("Intensity")]
    [SerializeField] public IntensityType intensityType;
    [SerializeField] public int intensityMaxUses;

    [Header("Winding")]
    [SerializeField] public bool useWind;
    [SerializeField] public float windDuration;

    [Header("Movement")]
    [SerializeField] public bool allowDirectionUpdate;
    [SerializeField] public bool useMouseDirection; //i hate that im doing this, this one needs to go at some point
    [SerializeField] public AnimationCurve HorizontalDisplacement;

    [Header("Attack Data")]
    [SerializeField] public AttackData attackData;
    [SerializeField] public BuffData[] selfAppliedBuffs;

    [Header("Chained Actions")]
    [SerializeField] public ActionKeyValuePair[] chainedActions;

    [Header("Visual Feedback")]
    [Tooltip("Insert prefab of the vfx you want playing when winding (leave null for nothing)")]
    [SerializeField] public GameObject windFeedback;
    [Tooltip("Insert prefab of the vfx you want playing when attacking (leave null for nothing)")]
    [SerializeField] public GameObject attackFeedback;
    [Tooltip("Insert prefab of the vfx you want playing when successfully hitting an attack (leave null for nothing)")]
    [SerializeField] public GameObject attackHitFeedback;

    //private EventInstance playerWalk;
    [Header("Sound Effects")]
    [SerializeField] private EventReference[] SFX;
    [SerializeField] private EventReference attackConnectSFX;

    public virtual ActionSO GetChainedAction(ActionSO previousAction) {
        foreach(ActionKeyValuePair pair in chainedActions) {
            if (pair.key == previousAction) {
                return pair.value;
            }
        }
        return this;
    }

    /*
    private void Start()
    {
        //playerWalk = AudioManager.instance.CreateEventInstance(FMODEvents.instance.dirtWalkSFX);
    }

    private void UpdateSound()
    {
        //if player moving then play sound
        //if (rb.linearVelocityX != 0 || rb.linearVelocityY != 0)
        {
            PLAYBACK_STATE playbackState;
            playerWalk.getPlaybackState(out playbackState);
            if (playbackState.Equals(PLAYBACK_STATE.STOPPED))
            {
                playerWalk.start();
            }
        }
        //if player stops moving
        else
        {
            playerWalk.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
        }
    }
    */

    //only triggered for the player. Ideally id have it so that enemy actions don't have this
    public virtual void PlayerActionTrigger(ref PlayerReference playerRef)
    {

    }

    public virtual void GeneralActionTrigger(ref CharacterReference characterRef)
    {
        
    }

    //events that can be triggered by animation events. key can be used to set up multiple events
    public virtual void ActionEventCall(ref CharacterReference characterRef, int key) {
        if (key == 2) {
            characterRef.cData.AddBuff(selfAppliedBuffs);
        }
    }
    public virtual void ActionEventCall(ref PlayerReference playerRef, int key) {

    }

    public virtual void PlaySFX(ref CharacterReference characterRef, int index) {
        AudioManager.instance.PlayOneShot(SFX[index], characterRef.cData.transform.position);
        //Debug.Log("Playing " + SFX[index]);
    }

    public virtual void ConnectAttack(ref CharacterReference attackerRef, Vector3 hitLocation, params GameObject[] otherEntities) {
        if (!attackConnectSFX.IsNull) {
            AudioManager.instance.PlayOneShot(attackConnectSFX, attackerRef.cData.transform.position);
            //Debug.Log("Playing " + attackConnectSFX);
        }
        if (attackHitFeedback != null) {
            attackerRef.vfxSpawner.SpawnAttackHitVFX(this, hitLocation, otherEntities);
        }
    }
}
