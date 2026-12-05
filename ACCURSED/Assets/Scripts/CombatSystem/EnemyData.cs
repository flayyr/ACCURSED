using UnityEngine;

public class EnemyData : CharacterData
{
    [Header("Enemy Data")]
    [Header("Stagger")]
    [SerializeField] private float staggerBaseMax;
    [SerializeField] private float staggerBuildUp;
    [SerializeField] private float staggerRecovery;
    [SerializeField] private float staggerRecoveryDelay;
    [SerializeField] private float staggerDecay;
    public float staggerCurrent { get; private set; }
    private float staggerMax;
    private float staggerRecoveryTimer = 0f;

    public bool AddStagger(float amount)
    {
        staggerCurrent += amount;
        if (staggerCurrent >= staggerMax)
        {
            staggerCurrent-=staggerMax;
            staggerMax += staggerBuildUp;
            return true;
        }
        return false;
    }

}
