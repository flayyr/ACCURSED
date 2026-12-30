using System;
using System.Security.Claims;
using MoreMountains.Feedbacks;
using UnityEngine;

[Serializable]
public struct PlayerReference
{
    public HurtBox hurtBox;
    public HitBox hitBox;
    public MMF_Player hitFeedback;

    public PlayerData playerData;
    public PlayerActionManager playerActionManager;
    public PlayerActionKit playerActionKit;
}

public class PlayerData : CharacterData
{
    public event Action OnHealChargeUpdate;
    public event Action OnVitalityUpdate;
    public event Action OnRemembranceChargeUpdate;
    public event Action<BuffType> OnDebuffApplied;

    public bool controlEnabled { get; private set; } = true;
    // Keep gameplay requests independent from temporary UI locks.
    private bool controlRequested = true;
    private bool uiControlBlocked;
    public bool ControlRequested => controlRequested;

    [Header("Player Data")]
    [SerializeField] public PlayerReference playerRef;

    [SerializeField] private int maxHealCharge = 3;
    [SerializeField] public float maxVitality = 10;
    [SerializeField] public float freezeDrainPerSecond = 0.5f;
    [Space]
    [SerializeField] float sprintTransitionDuration = .5f; 

    private float maxRemembranceCharge;

    [HideInInspector] public int currentHealCharge;
    [HideInInspector] public float currentVitality;
    [HideInInspector] public float currentRemembranceCharge;

    [HideInInspector] public float currentVitalityFreeze;
    [HideInInspector] public float totalVitalityFreeze = 1;

    public int pursuingEnemyCount { get; set; }

    float sprintProgress;

    protected override void Start() {
        base.Start();

        OnHealChargeUpdate?.Invoke();
        OnVitalityUpdate?.Invoke();
        OnRemembranceChargeUpdate?.Invoke();  // combatUI might not have initialized the UI in player abilities yet
    }

    protected override void Update() {
        base.Update();

        if (currentVitalityFreeze > 0) {
            UpdateVitality(freezeDrainPerSecond * Time.deltaTime);
        }

#if UNITY_EDITOR
        if (Input.GetKeyDown(KeyCode.Minus)) {
            UpdateHealth(-1);
        }
#endif
    }

    public override void CallActionEvent(int key) {
        base.CallActionEvent(key);
        currentAction.actionSO.ActionEventCall(ref playerRef, key);
    }

    public void SetControlEnabled(bool enabled) {
        controlRequested = enabled;
        ApplyControlState();
    }

    public void SetUIControlBlocked(bool blocked) {
        if (uiControlBlocked == blocked) return;
        uiControlBlocked = blocked;
        ApplyControlState();
    }

    private void ApplyControlState() {
        SetMoveInputDirection(Vector2.zero);
        controlEnabled = controlRequested && !uiControlBlocked;
    }


    protected override void UpdateMovementState()
    {
        if (isIdle && moveInputDirection != Vector2.zero)
        {
            currDirection = moveInputDirection;
            if (sprintInput)
            {
                sprintProgress += Time.deltaTime;
                movementState = sprintProgress > sprintTransitionDuration ? BaseMoveState.Sprint : BaseMoveState.SprintTransition;
            }
            else if (walkInput)
            {
                movementState = BaseMoveState.Walk;
                sprintProgress = 0;
            }
            else
            {
                movementState = BaseMoveState.Run;
                sprintProgress = 0;
            }
        }
        else
        {
            movementState = BaseMoveState.None;
            sprintProgress = 0;
        }
    }


    public bool UseHealCharge() {
        if (CanHeal()) {
            UpdateHealth(1);
            currentHealCharge--;
            OnHealChargeUpdate?.Invoke();

            UpdateVitality(0);
            return true;
        }
        return false;
    }

    public bool CanHeal() {
        return currentHealCharge > 0 && currHP < maxHP;
    }

    public void SetVitalityFreeze(float freezeAmount) {
        totalVitalityFreeze = freezeAmount;
        currentVitalityFreeze = freezeAmount;
        UpdateVitality(0);
        if (freezeAmount > 0)
            OnDebuffApplied?.Invoke(BuffType.RimeflowerFreeze);
    }

    public float UpdateVitality(float vitalityChange) {
        float trueVitalityGain = vitalityChange;
        if (currentVitalityFreeze > 0) {
            currentVitalityFreeze -= vitalityChange;
            if (currentVitalityFreeze < 0) {
                trueVitalityGain = -currentVitalityFreeze;
                currentVitalityFreeze = 0;
            } else {
                trueVitalityGain = 0;
            }
        }

        currentVitality += trueVitalityGain;

        if (currentVitality >= maxVitality && currentHealCharge < maxHealCharge) {
            currentHealCharge++;
            currentVitality -= maxVitality;
            OnHealChargeUpdate?.Invoke();
        }
        currentVitality = Math.Min(currentVitality, maxVitality);
        OnVitalityUpdate?.Invoke();

        return currentVitality;
    }

    public float UpdateRemembranceCharge(float remembranceChargeChange) {
        currentRemembranceCharge += remembranceChargeChange;
        currentRemembranceCharge = Mathf.Clamp(currentRemembranceCharge, 0f, maxRemembranceCharge);
        OnRemembranceChargeUpdate?.Invoke();

        return currentRemembranceCharge;
    }

    public override void Reset() {
        base.Reset();

        SetHealChargeMax();
        currentVitality = 0;
        currentRemembranceCharge = maxRemembranceCharge;
        currentVitalityFreeze = 0;

        OnHealChargeUpdate?.Invoke();
        OnVitalityUpdate?.Invoke();
        OnRemembranceChargeUpdate?.Invoke();

        pursuingEnemyCount = 0;

        actionState = ActionState.Idle;
    }

    public void SetHealChargeMax() {
        currentHealCharge = maxHealCharge;
    }

    public void SetMaxRemembranceCharge(float maxRemembranceCharge) {
        this.maxRemembranceCharge = Mathf.Max(0f, maxRemembranceCharge);
        currentRemembranceCharge = Mathf.Clamp(currentRemembranceCharge, 0f, this.maxRemembranceCharge);
        OnRemembranceChargeUpdate?.Invoke();
    }

    protected override void ResolveBuff(BuffData buffData, bool isApplying) {
        base.ResolveBuff(buffData, isApplying);
        switch (buffData.type) {
            case BuffType.RimeflowerFreeze:
                if (isApplying)
                    playerRef.playerData.SetVitalityFreeze(buffData.amount);
                break;
            default:
                break;
        }
    }

}
