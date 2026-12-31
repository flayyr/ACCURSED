using SaintsField.Playa;
using SaintsField;
using UnityEngine;
using UnityEngine.AI;
using System;
using Random = UnityEngine.Random;

public class EnemyControllerNew : MonoBehaviour//replaces character controller for enemies
{
    public Action OnPursueStart;

    public enum EnemyState {
        neutral,   // idling and patrolling within a radius
        pursuing,  // chasing and attacking the player
    }

    #region State
    [LayoutStart("State", ELayout.FoldoutBox)]
    public EnemyState enemyState;
    #endregion

    #region Neutral Patrol
    [LayoutStart("Patrolling", ELayout.FoldoutBox)]
    [SerializeField] protected float patrolRadius;
    [SerializeField] protected LayerMask obstacleLayers;
    [SerializeField] protected float waypointTolerance;
    [SerializeField] protected float patrolWaitMin;
    [SerializeField] protected float patrolWaitMax;
    [SerializeField][ReadOnly] protected float patrolWaitTimer;
    [SerializeField][ReadOnly] protected Vector2 patrolOrigin;
    [SerializeField][ReadOnly] protected Vector2 patrolTarget;
    [SerializeField][ReadOnly] protected bool waitingAtWaypoint = true;
    #endregion

    #region Pursuing
    [LayoutStart("Pursuit Ranges", ELayout.FoldoutBox)]
    [SerializeField] protected float detectionRadius;
    [SerializeField] protected float attackRange;
    [Tooltip("stops at min range while chasing the player")]
    [SerializeField] protected float stopRangeMin = 2;
    [Tooltip("starts chasing again after player leaves max range")]
    [SerializeField] protected float stopRangeMax = 4;
    [SerializeField] protected float loseSightRadius;
    #endregion

    #region Pathfinding
    [LayoutStart("Pathfinding", ELayout.FoldoutBox)]
    [SerializeField][ReadOnly] protected NavMeshAgent agent;
    [SerializeField] protected float stoppingDistance = 0.2f;
    #endregion

    #region References
    [SerializeField][ReadOnly] protected Transform playerTransform;

    protected ActionManager cActionManager;
    protected EnemyData cData;
    protected ActionQueuer actionQueuer;
    protected EnemyActionKit enemyActionKit;
    #endregion

    protected float attackCooldownTimer;

    protected virtual void Start() {
        waitingAtWaypoint = true;
        patrolTarget = Vector2.zero;
        GetComponents();
        patrolOrigin = transform.position;
        playerTransform = PersistentPlayer.Instance.transform;

        // The agent only supplies path corners here; CharacterMovement's Rigidbody2D does the actual moving,
        // so we drive movement/rotation ourselves and keep the agent's internal position in sync each frame.
        agent.updatePosition = false;
        agent.updateRotation = false;
        agent.updateUpAxis = false;
        agent.stoppingDistance = stoppingDistance;
    }

    void GetComponents() {
        agent = GetComponent<NavMeshAgent>();

        cActionManager = GetComponent<ActionManager>();
        cData = GetComponent<EnemyData>();
        enemyActionKit = GetComponent<EnemyActionKit>();
        actionQueuer = GetComponent<ActionQueuer>();
    }

    void Update() {
        StateUpdate();
        TimerUpdates();
    }

    public void Reset() {
        enemyState = EnemyState.neutral;
        PickNewPatrolTarget();
    }

    void TimerUpdates() {
        if (waitingAtWaypoint) {
            if (enemyState == EnemyState.neutral)
                StopMoving();
            patrolWaitTimer -= Time.deltaTime;
            if (patrolWaitTimer <= 0) {
                waitingAtWaypoint = false;
                PickNewPatrolTarget();
            }
        }
    }
    void StateUpdate() {
        switch (enemyState) {
            case EnemyState.neutral:
                NeutralUpdate();
                CheckForPlayer();
                HandleMovement();
                break;

            case EnemyState.pursuing:
                PursuingUpdate();
                CheckLoseSight();
                break;
        }
    }


    #region Neutral
    void NeutralUpdate() {
        if (waitingAtWaypoint) {
            cData.SetMoveInputDirection(Vector2.zero);
            return;
        }

        float distToWaypoint = Vector2.Distance(transform.position, patrolTarget);
        if (distToWaypoint <= waypointTolerance) {
            ArriveAtWaypoint();
        } else {
            SetTargetPosition(patrolTarget);
        }
    }

    void PickNewPatrolTarget() {
        Vector2 offset = Random.insideUnitCircle * patrolRadius;
        while (Physics2D.OverlapPoint(offset, obstacleLayers)) {
            offset = Random.insideUnitCircle * patrolRadius;
        }
        patrolTarget = patrolOrigin + offset;
    }

    void ArriveAtWaypoint() {
        cData.SetMoveInputDirection(Vector2.zero);
        waitingAtWaypoint = true;
        patrolWaitTimer = Random.Range(patrolWaitMin, patrolWaitMax);
    }

    void CheckForPlayer() {
        if (playerTransform == null) return;

        float distToPlayer = Vector2.Distance(transform.position, playerTransform.position);
        if (distToPlayer <= detectionRadius) {
            enemyState = EnemyState.pursuing;

            OnPursueStart?.Invoke();
            PersistentPlayer.playerDataInstance.pursuingEnemyCount++;


            if (cData.isBoss) {
                BossHealthBarUI.instance.SetEnemyData(cData);
            }
        }
    }
    #endregion


    #region Pursuing
    float restTimer = 0;
    bool stopped = false;

    protected virtual void PursuingUpdate() {
        if (playerTransform == null) return;

        // Aim movementInput at the player so attacks step/face the right way,
        // even on frames where we hold position.
        Vector2 toPlayer = ((Vector2)playerTransform.position - (Vector2)transform.position);
        float distToPlayer = toPlayer.magnitude;
        toPlayer = toPlayer.normalized;

        if (restTimer > 0) {
            restTimer -= Time.deltaTime;
        }

        if (distToPlayer <= attackRange) {
            // In range: face the player, hold position, and start a combo if idle.
            float stopRange = stopped? stopRangeMax : stopRangeMin;

            if (cData.isIdle) {
                if (distToPlayer > stopRange) {
                    cData.SetMoveInputDirection(toPlayer);
                } else {
                    cData.SetMoveInputDirection(Vector2.zero);
                    cData.SetCurrDirection(toPlayer);
                }
            }

            if(restTimer<=0 && !(cData.actionState is ActionState.Stunned or ActionState.StunnedCancellable))
                enemyActionKit.TryQueueAction();
        } else {
            // Out of range: only break off if we aren't mid-combo, then close the gap.
            if (cData.isIdle) {
                HandleMovement();
                SetTargetPosition(playerTransform.position);
            }
        }
    }

    public void UpdateAimDirection() {
        Vector2 toPlayer = ((Vector2)playerTransform.position - (Vector2)transform.position);
        toPlayer = toPlayer.normalized;
        cData.SetCurrDirection(toPlayer);
    }

    public void StartRest(float restDuration) {
        restTimer = restDuration;
    }

    void CheckLoseSight() {
        if (playerTransform == null) return;

        float distToPlayer = Vector2.Distance(transform.position, playerTransform.position);
        if (distToPlayer > loseSightRadius) {
            enemyState = EnemyState.neutral;
            StopMoving();
            PickNewPatrolTarget();

            if (cData.isBoss) {
                BossHealthBarUI.instance.Hide(cData);
            }

            PersistentPlayer.playerDataInstance.pursuingEnemyCount--;
        }
    }
    #endregion


    #region Pathfinding
    public void HandleMovement() {
        // CharacterMovement's Rigidbody2D is what actually moves us, so keep the agent's
        // internal position pinned to our real position instead of letting it move us.
        agent.nextPosition = transform.position;

        if (!agent.hasPath) return;

        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance) {
            StopMoving();
            return;
        }

        Vector2 moveDir = (Vector2)agent.steeringTarget - (Vector2)transform.position;
        cData.SetMoveInputDirection(moveDir);
    }

    public void StopMoving() {
        if (agent.hasPath)
            agent.ResetPath();
        //cMovement.movementInput = Vector2.zero;
        cData.SetMoveInputDirection(Vector2.zero);
    }

    public void SetTargetPosition(Vector3 targetPosition) {
        agent.SetDestination(targetPosition);
    }
    #endregion

    void OnDrawGizmos() {
        Gizmos.color = Color.green;
        if (agent != null && agent.hasPath) {
            Vector3[] corners = agent.path.corners;
            for (int i = 0; i < corners.Length - 1; i++) {
                Gizmos.DrawLine(corners[i], corners[i + 1]);
            }
        }
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, loseSightRadius);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(patrolOrigin, patrolRadius);
    }
}
