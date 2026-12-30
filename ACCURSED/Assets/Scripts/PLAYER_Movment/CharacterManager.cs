using System;
using System.Collections.Generic;
using MoreMountains.Feedbacks;
using UnityEngine;

[Obsolete]
public class CharacterManager : MonoBehaviour
{
    //This script processes actions from actionQueuer. It handles both movement and combat

    //[SerializeField] protected HitBox hitBox;
    //[SerializeField] protected Collider2D characterCollider;
    //[SerializeField] protected ContactFilter2D contactFilter;
    //[SerializeField] protected CharacterReference characterRef;
    //[Header("Stagger")]
    //[SerializeField] protected float staggerDuration;

    //protected ActionQueuer actionQueuer;
    //protected CharacterAnimator cAnim;
    //protected CharacterMovement cMove;

    //public ActionInstance currAction = null;

    //[Header("Exposed for Debug")]
    //[SerializeField]protected ActionState combatState = ActionState.Idle;

    //protected float windTimer = 0;
    //protected float stunTimer = 0;
    //protected float stunCancelTimer = 0;
    //protected float staggerTimer = 0;

    //private void Awake()
    //{
    //    actionQueuer = GetComponent<ActionQueuer>();
    //    cAnim = GetComponent<CharacterAnimator>();
    //    cMove = GetComponent<CharacterMovement>();
    //}

    //protected virtual void OnEnable()
    //{
    //    combatState = ActionState.Idle;
    //    currAction = null;
    //    windTimer = 0;

    //    actionQueuer.OnActionQueued += PlayNextAction;
    //    cAnim.OnActionFinished += OnActionFinish;
    //    cAnim.OnDodgeCancellable += OnDodgeCancellable;
    //}

    //protected virtual void OnDisable()
    //{
    //    actionQueuer.OnActionQueued -= PlayNextAction;
    //    cAnim.OnActionFinished -= OnActionFinish;
    //    cAnim.OnDodgeCancellable -= OnDodgeCancellable;
    //}

    //protected virtual void Update()
    //{
    //    if (combatState is ActionState.Stunned or ActionState.StunnedCancellable)
    //        UpdateStunTimer();
    //    if (combatState is ActionState.Winding)
    //        UpdateWindTimer();

    //    UpdateMovement();
    //    UpdateBuffs();
    //}

    //#region Combat

    ////all winds have a max wind time and will end once timer runs out
    //protected void UpdateWindTimer()
    //{
    //    if (windTimer > 0)
    //    {
    //        windTimer -= Time.deltaTime;
    //        if (windTimer <= 0)
    //        {
    //            EndWind();
    //        }
    //    }
    //}

    //protected void UpdateStunTimer()
    //{
    //    if (stunCancelTimer > 0)
    //    {
    //        stunCancelTimer -= Time.deltaTime;
    //        if (stunCancelTimer <= 0)
    //        {
    //            stunCancelTimer = 0;
    //            combatState = ActionState.StunnedCancellable;
    //        }
    //    }

    //    if (stunTimer > 0)
    //    {
    //        stunTimer -= Time.deltaTime;
    //        if (stunTimer <= 0)
    //        {
    //            stunTimer = 0;
    //            cAnim.SetStunned(false);
    //            combatState = ActionState.Idle;
    //        }
    //    }

    //    if (staggerTimer > 0)
    //    {
    //        staggerTimer -= Time.deltaTime;
    //        if (staggerTimer <= 0)
    //        {
    //            staggerTimer = 0;
    //            cAnim.SetStagger(false);
    //            combatState = ActionState.Idle;
    //        }
    //    }
    //}

    ////event call from animator, runs when lastest action animation ends
    //protected void OnActionFinish()
    //{
    //    combatState = ActionState.Idle;
    //    if (currAction != null) {
    //        currAction.finishTime = Time.time;
    //        currAction.onFinish?.Invoke();
    //    } else
    //        Debug.LogError("CURR ACTION NULL");
    //    UpdateDirection();
    //    PlayNextAction();
    //}

    //protected void OnDodgeCancellable()
    //{
    //    if (combatState != ActionState.Idle)
    //    {
    //        combatState = ActionState.StunnedCancellable;
    //    }
    //}

    //protected void PlayNextAction()
    //{
    //    if (combatState is ActionState.Idle)//only perform actions when idle
    //    {
    //        currAction = actionQueuer.GetNextAction();//gets next action from queuer, null if queue empty

    //        if (currAction != null)
    //        {
    //            PlayCurrentAction();
    //        }
    //    }
    //}

    //protected virtual void PlayCurrentAction()
    //{
    //    currAction.loaded = true;
    //    currAction.loadTime = Time.time;

    //    //hitBox.SetAttackData(currAction.actionSO.attackData);//sets attack data into hitbox
    //    hitBox.SetAction(currAction.actionSO);//for attack hit vfx
    //    cAnim.SetCurrentAction(currAction.actionSO);//for wind/attack vfx

    //    //start winding
    //    cAnim.SetWind(true);
    //    combatState = ActionState.Winding;
    //    windTimer = currAction.actionSO.windDuration;
    //    cAnim.SwitchAnimationState(currAction.actionSO.windAnimationState);

    //    //end wind immediately if released key early (set thru PlayerAttacker), or the action has no wind
    //    if (currAction.skipWind || windTimer <= 0)
    //    {
    //        EndWind();
    //    }
    //}

    //protected void PlayActionInstantly(ActionSO action)
    //{
    //    currAction = new ActionInstance(action, Time.time);
    //    PlayCurrentAction();
    //}

    //public void SkipWind(ActionInstance attackInstance)
    //{
    //    if (attackInstance != currAction || combatState is not ActionState.Winding) return; //make sure currAttack is the same instance to be skipped

    //    EndWind();
    //}

    //protected virtual void EndWind()
    //{
    //    currAction.startTime = Time.time;

    //    windTimer = 0;
    //    cAnim.SetWind(false);
    //    combatState = ActionState.Acting;

    //    Launch(moveDir, currAction.actionSO.attackData.stepAmount, true);

    //    currAction.actionSO.GeneralActionTrigger(ref characterRef);
    //}

    ////gets stunned when hit, called by hurtbox
    //public void Stun(float stunDuration, float timeBeforeCancellable)
    //{
    //    if (stunDuration <= 0) return;


    //    combatState = ActionState.Stunned;
    //    cAnim.SetStunned(true);//for stun animations
    //    actionQueuer.ClearActions();

    //    hitBox.gameObject.SetActive(false);

    //    if (currAction != null) {
    //        currAction.interrupted = true;
    //        currAction = null;
    //    }

    //    if (stunTimer < stunDuration)
    //        stunTimer = stunDuration;

    //    stunCancelTimer = stunTimer<timeBeforeCancellable? stunTimer : timeBeforeCancellable;

    //    if (stunCancelTimer <= 0)
    //    {
    //        combatState = ActionState.StunnedCancellable;
    //    }
    //}

    //public void Stagger(float staggerValue)
    //{
    //    if (staggerValue <= 0 || staggerDuration <=0) return;

    //    combatState = ActionState.Stunned;
    //    cAnim.SetStagger(true);//for stagger animations
    //    actionQueuer.ClearActions();

    //    hitBox.gameObject.SetActive(false);

    //    if (currAction != null)
    //    {
    //        currAction.interrupted = true;
    //        currAction = null;
    //    }

    //    staggerTimer = staggerDuration;
    //}

    //public virtual void ParrySuccess(Vector2 parryPoint, GameObject originObject)
    //{
    //    hitBox.ParrySuccess(parryPoint, originObject);
    //}
    //#endregion

    //#region Movement
    ////moveState is only None or Run for NPCs.
    //protected BaseMoveState moveState = BaseMoveState.None;

    //protected Vector2 moveInput;
    //protected Vector2 currDir = Vector2.down;
    //protected Vector2 moveDir = Vector2.down;
    //protected Vector2 facingDir = Vector2.down;


    //protected bool walkInput;
    //protected bool sprintInput;

    ////called by controller scripts
    //public void MoveInput(Vector2 input)
    //{
    //    moveInput = input;

    //    if (moveInput != Vector2.zero)
    //        currDir = moveInput;

    //    if (combatState is ActionState.Idle)
    //        UpdateDirection();
    //}

    ////updates animator direction
    //protected void UpdateDirection()
    //{
    //    moveDir = currDir;
    //    facingDir = cAnim.SetFacingDirection(moveDir);
    //}

    //protected void UpdateMovement()
    //{
    //    if (combatState is ActionState.Idle && cMove.movementState is CharacterMovement.MovementState.normal)
    //    {
    //        FigureOutMovementState();

    //        //sets move speed and animator parameter depending on movestate, mostly for player
    //        cMove.SetMoveSpeed(moveState);
    //        cAnim.SetMoveState((int)moveState);

    //        cMove.BaseMove(moveInput);
    //    }
    //    else
    //    {
    //        moveState = BaseMoveState.None;
    //        cAnim.SetMoveState(0);

    //        if (currAction != null)
    //        {
    //            //if (currAction.startTime != -1)
    //            //{
    //            //    HandleHorizontalDisplacement(currAction.startTime, currAction.actionSO.HorizontalDisplacement);
    //            //}
    //            //else if (currAction.loadTime != -1)
    //            //{
    //                HandleHorizontalDisplacement(currAction.loadTime, currAction.actionSO.HorizontalDisplacement);
    //            //}
    //        }
            
    //    }
    //}

    //private void HandleHorizontalDisplacement(float startTime, AnimationCurve displacementCurve)
    //{
    //    float timeSincePlayed = Time.time - startTime;
    //    float moveAmt = displacementCurve.Evaluate(timeSincePlayed + Time.deltaTime) - displacementCurve.Evaluate(timeSincePlayed);

    //    Vector3 moveDist = (Vector3)moveDir * moveAmt;

    //    RaycastHit2D[] raycastInfos = new RaycastHit2D[10];
    //    if (characterCollider.Cast(moveDist, contactFilter, raycastInfos, moveDist.magnitude) == 0)
    //    {
    //        transform.position += moveDist;
    //    }
    //}


    //public void SetWalkInput(bool walk)
    //{
    //    walkInput = walk;
    //}
    //public void SetSprintInput(bool sprint)
    //{
    //    sprintInput = sprint;
    //}

    //protected void FigureOutMovementState()
    //{
    //    if (moveInput == Vector2.zero)
    //    {
    //        moveState = BaseMoveState.None;
    //        return;
    //    }

    //    if (sprintInput)
    //    {
    //        moveState = BaseMoveState.Sprint;
    //    }
    //    else
    //    {
    //        if (walkInput)
    //        {
    //            moveState = BaseMoveState.Walk;
    //        }
    //        else
    //        {
    //            moveState = BaseMoveState.Run;
    //        }
    //    }
    //}

    //public void Launch(Vector2 moveInput, float launchForce, bool resetVel)
    //{
    //    cMove.Knockback(moveInput, launchForce, resetVel);
    //}

    ////leaving this here as reference since I haven't implemented this yet
    //void IdleUpdate()
    //{
    //    if (combatState is ActionState.Idle)
    //    {
    //        if (moveInput == Vector2.zero) // not moving
    //        {
    //            //idleTime -= Time.deltaTime; // timer for when the play the special idle animation

    //            //cAnimator.SetMoveState(0);

    //            //if (idleTime < 0) // time to play the special idle animation
    //            //{
    //            //    idleTime = timeTillSpecialIdle; // reset timer
    //            //    cAnimator.Play(idles[UnityEngine.Random.Range(1, idles.Count)]); // play special animation
    //            //    doingIdleSpecial = true;
    //            //}
    //            //else if (!cAnimator.IsCurrentState(idles[0])) // if the animation if currently not the normal idle animation
    //            //{
    //            //    if (doingIdleSpecial)
    //            //    {
    //            //        if (cAnimator.GetCurrentNormalizedTime() >= 1f)
    //            //        {
    //            //            cAnimator.Play(idles[0]);
    //            //            doingIdleSpecial = false;
    //            //        }
    //            //    }
    //            //    else
    //            //        cAnimator.Play(idles[0]);
    //            //}
    //        }
    //        else
    //        {
    //            //doingIdleSpecial = false;

    //            //idleTime = timeTillSpecialIdle;

    //            //string targetAnim = sprint ? movements[2] : walk ? movements[0] : movements[1];

    //            //if (!cAnimator.IsCurrentState(targetAnim))
    //            //    cAnimator.Play(targetAnim);

    //            //cAnimator.SetMoveState(sprint ? 3 : walk ? 1 : 2); //1=walk, 2=run, 3=sprint, 0=not moving
    //        }
    //    }
    //    else
    //    {
    //        //doingIdleSpecial = false;
    //    }
    //}

    //#endregion


    //#region Buffs
    //struct BuffInstance {
    //    public BuffData data;
    //    public float startTime;
    //    public BuffInstance(BuffData data,  float startTime) {
    //        this.data = data;
    //        this.startTime = startTime;
    //    }
    //}

    //List<BuffInstance> buffInstances = new List<BuffInstance>();

    //public void AddBuff(BuffData buffData) {
    //    AddBuff(new BuffInstance(buffData, Time.time));
    //    ResolveBuff(buffData, true);
    //}

    //protected virtual void ResolveBuff(BuffData buffData, bool isApplying) {
    //    switch (buffData.type) {
    //        case BuffType.DefenseMultiplier:
    //            characterRef.hurtBox.SetDefenseModifier(isApplying ? buffData.amount : 1);
    //            break;
    //        case BuffType.SpeedMultiplier:
    //            characterRef.cMovement.SetSpeedMultiplier(isApplying ? buffData.amount : 1);
    //            break;
    //        default:
    //            break;
    //    }
    //}

    //void AddBuff(BuffInstance newInstance) {
    //    for (int i = 0; i<buffInstances.Count; i++) {
    //        BuffInstance currBuff = buffInstances[i];

    //        if(currBuff.data.type == newInstance.data.type) {
    //            currBuff.startTime = newInstance.startTime;
    //            currBuff.data.duration = Mathf.Max(currBuff.data.duration, newInstance.data.duration);
    //            return;
    //        }
    //    }
    //    buffInstances.Add(newInstance);
    //}

    //void UpdateBuffs() {
    //    for (int i = 0; i < buffInstances.Count; i++) {
    //        BuffInstance currBuff = buffInstances[i];
    //        if (currBuff.data.duration < 0) {
    //            buffInstances.RemoveAt(i);
    //            i--;
    //        }
    //        else if (currBuff.startTime + currBuff.data.duration < Time.time) {
    //            ResolveBuff(currBuff.data, false);
    //            buffInstances.RemoveAt(i);
    //            i--;
    //        }
    //    }
    //}
    //#endregion

    //public ActionState GetCombatState() => combatState;
    //public BaseMoveState GetMoveState() => moveState;
    //public Vector2 GetFacingDirection() => facingDir;
    //public ActionInstance GetCurrAction()=>currAction;
}
