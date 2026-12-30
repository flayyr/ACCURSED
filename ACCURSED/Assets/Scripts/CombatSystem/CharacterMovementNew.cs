using UnityEngine;

public class CharacterMovementNew : MonoBehaviour
{
    [SerializeField] private float moveAcceleration = 100;
    [SerializeField] private float baseMovementSpeed;
    [SerializeField] private float fasterMovementSpeed;
    [SerializeField] private float slowerMovementSpeed;
    [SerializeField] private float sprintSpeedUpInterpolateRate = 10f;

    private float speedMultiplier = 1;
    private float movementSpeed;
    private float targetMovementSpeed;

    CharacterData cData;

    #region References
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

    private void Update() {
        if (cData.isIdle) {
            SetMoveSpeed(cData.movementState);
            BaseMove(cData.moveInputDirection);
        } else {
            SetMoveSpeed(cData.movementState);
            BaseMove(Vector2.zero);

            if(cData.currentAction != null) {
                HandleHorizontalDisplacement(cData.currentAction.loadTime, cData.currentAction.actionSO.HorizontalDisplacement);
            }
        }
    }

    #region Basic Movement
    public void BaseMove(Vector2 moveInput) {
        if(targetMovementSpeed>movementSpeed)
            movementSpeed = Mathf.Lerp(movementSpeed, targetMovementSpeed, 1 - Mathf.Exp(-sprintSpeedUpInterpolateRate * Time.deltaTime));
        else
            movementSpeed = targetMovementSpeed;
        Vector2 targetVelocity = moveInput.normalized * movementSpeed * speedMultiplier;

        rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, targetVelocity, moveAcceleration * Time.deltaTime);
    }

    public void SetMoveSpeed(BaseMoveState moveState) {
        switch (moveState) {
            case BaseMoveState.Walk:
                targetMovementSpeed = slowerMovementSpeed;
                break;
            case BaseMoveState.Run:
                targetMovementSpeed = baseMovementSpeed;
                break;
            case BaseMoveState.Sprint:
                targetMovementSpeed = fasterMovementSpeed;
                break;
            case BaseMoveState.None:
                targetMovementSpeed = baseMovementSpeed;
                break;
        }
    }

    //moves the character based on the horizontal displacement curve of the current action.
    private void HandleHorizontalDisplacement(float startTime, AnimationCurve displacementCurve) {
        float timeSincePlayed = Time.time - startTime;
        float moveAmt = displacementCurve.Evaluate(timeSincePlayed + Time.deltaTime) - displacementCurve.Evaluate(timeSincePlayed);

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
        //rb.AddForce(direction * pushPower, ForceMode2D.Impulse);
        rb.linearVelocity = direction * pushPower;
    }

    public void SetSpeedMultiplier(float multiplier) { speedMultiplier = multiplier; }
}
