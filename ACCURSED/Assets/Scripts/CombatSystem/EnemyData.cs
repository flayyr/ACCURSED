using UnityEngine;

public class EnemyData : CharacterData
{
    [Header("Enemy Data")]
    [SerializeField] public bool isBoss;
    [Header("Stagger")]
    [SerializeField] private float staggerBaseMax = 20;
    [SerializeField] private float staggerBuildUp = 5;
    [SerializeField] private float staggerRecovery = 3;
    [SerializeField] private float staggerRecoveryDelay = 1;
    [SerializeField] private float staggerDecay = 2;
    [SerializeField] public float staggerDuration = 0.5f;
    [Header("Revenge")]
    [SerializeField] private float revengeMaxValue = 1500;
    [SerializeField] private float revengeCutOff = 500;
    [SerializeField] private float revengeCooldownDuration = 5;

    public float currStagger { get; private set; }
    private float maxStagger;
    private float staggerRecoveryTimer = 0f;

    public bool canRevenge { get; set; } = false;
    private float currRevenge = 0f;
    private float revengeCoolDownTimer = 0f;

    EnemyControllerNew eController;

    protected override void Start() {
        base.Start();
        eController = GetComponent<EnemyControllerNew>();
    }

    protected override void Update()
    {
        base.Update();
        UpdateStagger();
        UpdateRevenge();
    }

    public override void Reset() {
        base.Reset();
        if(eController == null)
            eController = GetComponent<EnemyControllerNew>();
        eController.Reset();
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

    private void UpdateRevenge()
    {
        if (revengeCoolDownTimer > 0)
            revengeCoolDownTimer -= Time.deltaTime;
    }

    public override void UpdateHealth(float healthChange)
    {
        base.UpdateHealth(healthChange);
        if(healthChange<0)
            AddRevenge(-healthChange);
    }

    private void AddRevenge(float amount)
    {
        currRevenge += amount;
        if (currRevenge >= revengeCutOff)
        {
            if(Random.value < currRevenge / revengeMaxValue)
            {
                canRevenge = true;
                currRevenge = 0;
                revengeCoolDownTimer = revengeCooldownDuration;
            }
        }
    }

}
