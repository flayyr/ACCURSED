using UnityEngine;

public class RadialField : MonoBehaviour
{
    public enum FieldState { Idle, Expanding, Holding, Collapsing }

    [SerializeField, Min(0.01f)] float maxRadius = 5f;
    [SerializeField, Min(0.01f)] float expansionTime = 0.6f;
    [SerializeField, Min(0.01f)] float collapseTime = 0.6f;

    [Tooltip("On: holds at max radius before collapsing. Off: one-shot, collapses as soon as it reaches max radius.")]
    [SerializeField] bool held = true;
    [Tooltip("Seconds to hold at max radius. 0 holds until Release() is called.")]
    [SerializeField, Min(0f)] float holdTime = 0f;

    [SerializeField] bool playOnEnable = true;

    float timer;
    bool externallyDriven;
    float collapseStartRadius;
    float collapseLength;

    public float MaxRadius => maxRadius;
    public float CurrentRadius { get; private set; }
    public float Progress => CurrentRadius / maxRadius;
    public FieldState State { get; private set; }
    public bool Held { get => held; set => held = value; }
    public float HoldTime { get => holdTime; set => holdTime = Mathf.Max(0f, value); }

    void OnEnable()
    {
        CurrentRadius = 0f;
        State = FieldState.Idle;
        if (playOnEnable)
            Play();
    }

    [ContextMenu("Play")]
    public void Play()
    {
        State = FieldState.Expanding;
        timer = Progress * expansionTime;
    }

    [ContextMenu("Release")]
    public void Release()
    {
        if (State == FieldState.Expanding || State == FieldState.Holding)
            BeginCollapse();
    }

    public bool Contains(Vector3 worldPosition)
    {
        Vector2 delta = worldPosition - transform.position;
        return delta.sqrMagnitude <= CurrentRadius * CurrentRadius;
    }

    public void Drive(float driverMaxRadius, float driverRadius, FieldState driverState)
    {
        externallyDriven = true;
        maxRadius = Mathf.Max(driverMaxRadius, 0.01f);
        CurrentRadius = Mathf.Clamp(driverRadius, 0f, maxRadius);
        State = driverState;
    }

    void Update()
    {
        if (externallyDriven)
            return;

        float dt = Time.deltaTime;

        switch (State)
        {
            case FieldState.Expanding:
                timer += dt;
                CurrentRadius = maxRadius * Mathf.Clamp01(timer / expansionTime);
                if (timer >= expansionTime)
                {
                    CurrentRadius = maxRadius;
                    if (held)
                    {
                        State = FieldState.Holding;
                        timer = 0f;
                    }
                    else
                    {
                        BeginCollapse();
                    }
                }
                break;

            case FieldState.Holding:
                CurrentRadius = maxRadius;
                timer += dt;
                if (holdTime > 0f && timer >= holdTime)
                    BeginCollapse();
                break;

            case FieldState.Collapsing:
                timer += dt;
                CurrentRadius = collapseStartRadius * (1f - Mathf.Clamp01(timer / collapseLength));
                if (timer >= collapseLength)
                {
                    CurrentRadius = 0f;
                    State = FieldState.Idle;
                }
                break;
        }
    }

    void BeginCollapse()
    {
        State = FieldState.Collapsing;
        timer = 0f;
        collapseStartRadius = CurrentRadius;
        collapseLength = Mathf.Max(collapseTime * Progress, 0.01f);
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, maxRadius);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, CurrentRadius);
    }
#endif
}
