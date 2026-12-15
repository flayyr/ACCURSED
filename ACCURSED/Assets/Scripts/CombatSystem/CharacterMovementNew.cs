using UnityEngine;
using static UnityEngine.LowLevelPhysics2D.PhysicsShape;

public class CharacterMovementNew : MonoBehaviour
{
    [SerializeField] private float moveAcceleration = 100;
    [SerializeField] private float baseMovementSpeed;
    [SerializeField] private float fasterMovementSpeed;
    [SerializeField] private float slowerMovementSpeed;

    private float speedMultiplier = 1;
    private float movementSpeed;

    CharacterData cData;

    #region Refrences
    Rigidbody2D rb;
    #endregion

    void Start() {
        GetComponents();

        movementSpeed = baseMovementSpeed;
    }
    void GetComponents() {
        rb = GetComponent<Rigidbody2D>();
        cData = GetComponent<CharacterData>();
    }

    private void FixedUpdate() {
        if (cData.isIdle) {
            SetMoveSpeed(cData.movementState);
            BaseMove(cData.moveInputDirection);
        } else {
            BaseMove(Vector2.zero);

            if(cData.currentAction != null) {
                HandleHorizontalDisplacement(cData.currentAction.loadTime, cData.currentAction.actionSO.HorizontalDisplacement);
            }
        }
    }

    #region Basic Movement
    public void BaseMove(Vector2 moveInput) {
        Vector2 targetVelocity = moveInput.normalized * movementSpeed * speedMultiplier;

        rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, targetVelocity, moveAcceleration * Time.fixedDeltaTime);
    }

    public void SetMoveSpeed(BaseMoveState moveState) {
        switch (moveState) {
            case BaseMoveState.Walk:
                movementSpeed = slowerMovementSpeed;
                break;
            case BaseMoveState.Run:
                movementSpeed = baseMovementSpeed;
                break;
            case BaseMoveState.Sprint:
                movementSpeed = fasterMovementSpeed;
                break;
        }
    }

    //moves the character based on the horizontal displacement curve of the current action.
    private void HandleHorizontalDisplacement(float startTime, AnimationCurve displacementCurve) {
        float timeSincePlayed = Time.time - startTime;
        float moveAmt = displacementCurve.Evaluate(timeSincePlayed + Time.fixedDeltaTime) - displacementCurve.Evaluate(timeSincePlayed);

        Vector3 moveDist = cData.currDirection * moveAmt;

        RaycastHit2D[] raycastInfos = new RaycastHit2D[10];
        if (cData.characterCollider.Cast(moveDist, cData.movementCheckContactFilter, raycastInfos, moveDist.magnitude) == 0) {
            transform.position += moveDist;
        }
    }
    #endregion

    public void Knockback(Vector2 direction, float pushPower, bool resetVelocity) {
        if (resetVelocity)
            rb.linearVelocity = Vector2.zero;
        Debug.Log(pushPower);
        //rb.AddForce(direction * pushPower, ForceMode2D.Impulse);
        rb.linearVelocity = direction * pushPower;
    }

    public void SetSpeedMultiplier(float multiplier) { speedMultiplier = multiplier; }
}
