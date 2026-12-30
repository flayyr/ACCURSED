using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct CharacterReference
{
    public SpriteRenderer spriteRenderer;
    public HurtBox hurtBox;
    public HitBox hitBox;
    public CharacterStatistics cStats;
    public CharacterManager cManager;
    public VFXSpawner vfxSpawner;
    public CharacterData cData;
    public CharacterMovement cMovement;
    public CharacterMovementNew cMovementNew;
    public CharacterDeath cDeath;
    public ActionManager cActionManager;
}
public enum ActionState { Idle, Winding, Acting, Stunned, StunnedCancellable }
public enum BaseMoveState { None = 0, Walk = 1, Run = 2, Sprint = 3, SprintTransition = 4 }

public class CharacterData : MonoBehaviour
{
    const float _horizontalDirectionalPriority = 0.03f;

    [SerializeField] public string characterName;
    [SerializeField] public Collider2D characterCollider;
    [SerializeField] public ContactFilter2D movementCheckContactFilter;
    [SerializeField] public CharacterReference characterRef;
    [SerializeField] public float maxHP;

    public ActionInstance currentAction { get; set; }

    [SerializeField] public ActionState actionState;
    public bool isIdle { get { return actionState == ActionState.Idle; } }
    public BaseMoveState movementState { get; set; }
    public bool sprintInput { protected get; set; } = false;
    public bool walkInput { protected get; set; } = false;

    #region directions
    //current direction, cannot be zero
    public Vector2 currDirection { get; protected set; } = Vector2.down;

    //currently inputted direction, can be zero
    public Vector2 moveInputDirection {  get; private set; }

    //latest nonzero inputted direction
    public Vector2 aimedDirection { get; private set; }
    private Vector2 prevMoveInputDirection;

    //current direction translated into the othogonal directions
    public Vector2 facingDirection {get; private set;} = Vector2.down;
    Vector2[] orthogonalDirections = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };
    #endregion

    #region hp
    public event Action OnHealthUpdate;
    public float currHP { get;set; }
    bool dead = false;
    #endregion


    private void Awake() {
        currHP = maxHP;
    }

    protected virtual void Start() {
        Reset();
    }

    protected virtual void Update() {
        UpdateMovementState();
        UpdateBuffs();
        if (isIdle) {
            UpdateFacingDirection();
        }
    }

    protected virtual void UpdateMovementState() {
        if (isIdle && moveInputDirection != Vector2.zero) {
            currDirection = moveInputDirection;
            if(sprintInput) {
                movementState = BaseMoveState.Sprint;
            } else if (walkInput) {
                movementState = BaseMoveState.Walk;
            } else {
                movementState = BaseMoveState.Run;
            }
        } else {
            movementState = BaseMoveState.None;
        }
    }

    public virtual void CallActionEvent(int key) {
        currentAction?.actionSO.ActionEventCall(ref characterRef, key);
    }
    public virtual void PlayActionSFX(int index) {
        currentAction?.actionSO.PlaySFX(ref characterRef, index);
    }

    #region direction
    public void SetMoveInputDirection(Vector2 moveDir) {
        moveInputDirection = moveDir.normalized;
        if(moveInputDirection != Vector2.zero) {
            aimedDirection = moveInputDirection;
            prevMoveInputDirection = moveInputDirection;
        }
    }

    public Vector2 UpdateFacingDirection() {
        float[] dotToDirections = {
            Vector2.Dot(orthogonalDirections[0], currDirection),
            Vector2.Dot(orthogonalDirections[1], currDirection) + _horizontalDirectionalPriority,
            Vector2.Dot(orthogonalDirections[2], currDirection),
            Vector2.Dot(orthogonalDirections[3], currDirection) + _horizontalDirectionalPriority,
        };

        int outputIndex = 0;
        float largestDot = dotToDirections[0];

        for (int i = 1; i < dotToDirections.Length; i++) {
            if (dotToDirections[i] > largestDot) {
                outputIndex = i;
                largestDot = dotToDirections[i];
            }
        }
        facingDirection = orthogonalDirections[outputIndex];
        return facingDirection;
    }
    public void SetFacingDirection(Vector2 dir) { 
        facingDirection = dir;
    }

    public void SetAimDirectionToMovement() {
        aimedDirection = prevMoveInputDirection;
    }

    public void UpdateCurrDirection() {
        currDirection = aimedDirection;
    }
    public void SetCurrDirection(Vector2 target) {
        currDirection = target.normalized;
        aimedDirection = currDirection;
    }
    #endregion

    #region HP
    public float UpdateHealth(float healthChange) {
        if (dead) return currHP;

        currHP += healthChange;
        currHP = Mathf.Clamp(currHP, 0, maxHP);

        if (currHP == 0) {
            characterRef.cDeath.Die();
            dead = true;
        }

        OnHealthUpdate?.Invoke();

        return currHP;
    }

    public virtual void Reset() {
        dead = false;
        UpdateHealth(maxHP);

        GetComponent<ActionQueuer>().ClearActions();

        StopAllCoroutines();
    }
    #endregion

    #region Buffs
    struct BuffInstance {
        public BuffData data;
        public float startTime;
        public BuffInstance(BuffData data, float startTime) {
            this.data = data;
            this.startTime = startTime;
        }
    }

    List<BuffInstance> buffInstances = new List<BuffInstance>();

    public void AddBuff(BuffData[] buffDataList) {
        foreach (BuffData buffData in buffDataList) {
            ResolveBuff(buffData, AddBuff(new BuffInstance(buffData, Time.time)));
        }
    }

    protected virtual void ResolveBuff(BuffData buffData, bool isApplying) {
        switch (buffData.type) {
            case BuffType.DefenseMultiplier:
                characterRef.hurtBox.SetDefenseModifier(isApplying ? buffData.amount : 1);
                break;
            case BuffType.SpeedMultiplier:
                characterRef.cMovementNew.SetSpeedMultiplier(isApplying ? buffData.amount : 1);
                break;
            case BuffType.ShieldUp:
                bool alreadyApplied = RemoveBuffType(BuffType.ShieldUp);
                bool willApply = buffData.amount == 1;
                if (alreadyApplied == willApply) {
                    Debug.LogError("shield application mismatch!");
                }

                if (willApply) {
                    //raise
                    walkInput = true;
                } else {
                    //lower
                    walkInput = false;
                }
                break;
            default:
                break;
        }
    }

    bool RemoveBuffType(BuffType buffType) {
        for (int i = 0; i<buffInstances.Count; i++) {
            if (buffInstances[i].data.type == buffType) {
                buffInstances.RemoveAt(i);
                return true;
            }
        }
        return false;
    }

    public bool ContainsBuff(BuffType buffType) {
        for (int i = 0; i < buffInstances.Count; i++) {
            if (buffInstances[i].data.type == buffType) {
                return true;
            }
        }
        return false;
    }

    bool AddBuff(BuffInstance newInstance) {
        //returns if the newInstance is actually new not not already in the list
        for (int i = 0; i < buffInstances.Count; i++) {
            BuffInstance currBuff = buffInstances[i];

            if (currBuff.data.type == newInstance.data.type) {
                currBuff.startTime = newInstance.startTime;
                currBuff.data.duration = Mathf.Max(currBuff.data.duration, newInstance.data.duration);
                //not useful right now but potentially useful later
                //switch (newInstance.data.repeatBuffResolveType) {
                //    case RepeatBuffValueResolveType.UseLatest: currBuff.data.amount = newInstance.data.amount; break;
                //    case RepeatBuffValueResolveType.UseOldest: break;
                //    case RepeatBuffValueResolveType.Sum: currBuff.data.amount += newInstance.data.amount; break;
                //    case RepeatBuffValueResolveType.Max: Mathf.Max(currBuff.data.amount, newInstance.data.amount); break;
                //    case RepeatBuffValueResolveType.Min: Mathf.Min(currBuff.data.amount, newInstance.data.amount); break;
                //}

                return false;
            }
        }
        buffInstances.Add(newInstance);
        return true;
    }

    void UpdateBuffs() {
        for (int i = 0; i < buffInstances.Count; i++) {
            BuffInstance currBuff = buffInstances[i];
            if (currBuff.data.duration < 0) {
                //keep without removing, assume that ResolveBuff will remove it at some point

            }else if (currBuff.data.duration == 0) {
                //delete instantly without resolving
                buffInstances.RemoveAt(i);
                i--;
            } else if (currBuff.startTime + currBuff.data.duration < Time.time) {
                ResolveBuff(currBuff.data, false);
                buffInstances.RemoveAt(i);
                i--;
            }
        }
    }
    #endregion
}
