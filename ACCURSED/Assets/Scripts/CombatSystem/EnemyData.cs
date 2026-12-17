using UnityEngine;

public class EnemyData : CharacterData
{
    [Header("Enemy Data")]
    [Header("Stagger")]
    [SerializeField] private float staggerBaseMax = 20;
    [SerializeField] private float staggerBuildUp = 5;
    [SerializeField] private float staggerRecovery = 3;
    [SerializeField] private float staggerRecoveryDelay = 1;
    [SerializeField] private float staggerDecay = 2;
    [SerializeField] public float staggerDuration = 0.5f;
    public float currStagger { get; private set; }
    private float maxStagger;
    private float staggerRecoveryTimer = 0f;

    protected override void Update()
    {
        base.Update();
        UpdateStagger();
    }

    private void UpdateStagger()
    {
        staggerRecoveryTimer += Time.deltaTime;
        if (staggerRecoveryTimer > staggerRecoveryDelay && currStagger>0)
        {
            currStagger -= staggerRecovery * Time.deltaTime;
        }

        maxStagger -= staggerDecay * Time.deltaTime;
        maxStagger = Mathf.Max(maxStagger, staggerBaseMax);
    }

    public bool AddStagger(float amount)
    {
        currStagger += amount;
        if (currStagger >= maxStagger)
        {
            currStagger-=maxStagger;
            maxStagger += staggerBuildUp;
            return true;
        }
        return false;
    }

}
