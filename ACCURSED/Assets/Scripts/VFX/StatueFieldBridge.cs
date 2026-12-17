using UnityEngine;

[RequireComponent(typeof(RadialField))]
public class StatueFieldBridge : MonoBehaviour
{
    [SerializeField] StatueSeeingField seeingField;
    [SerializeField, Min(0f)] float radiusTolerance = 0.001f;

    RadialField field;

    void Awake()
    {
        field = GetComponent<RadialField>();
        if (seeingField == null)
            seeingField = GetComponentInParent<StatueSeeingField>();
    }

    void Update()
    {
        if (seeingField == null)
            return;

        float maxRadius = seeingField.MaxRadius;
        float radius = seeingField.CurrentRadius;
        field.Drive(maxRadius, radius, ResolveState(radius, maxRadius));
    }

    RadialField.FieldState ResolveState(float radius, float maxRadius)
    {
        if (seeingField.TargetSeeing)
            return radius >= maxRadius - radiusTolerance ? RadialField.FieldState.Holding : RadialField.FieldState.Expanding;

        return radius > radiusTolerance ? RadialField.FieldState.Collapsing : RadialField.FieldState.Idle;
    }
}
