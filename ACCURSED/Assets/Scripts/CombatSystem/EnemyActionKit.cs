using System;
using UnityEngine;

[Serializable]
class EnemyActionRequest {
    public Action<float> StartRest;

    public ActionSO action;
    public int priority;
    public float restTimeAfterPlay;
    public ActionRequirement[] requirements;

    public void UpdateLastPlayedTime() {
        lastPlayedTime = Time.time;
    }

    public void SetRestTimer() {
        StartRest?.Invoke(restTimeAfterPlay);
    }

    [HideInInspector] public float lastPlayedTime;
}

[Serializable]
struct ActionRequirement {
    public EnemyActionRequirementType requirementType;
    public Comparison comparison;
    public float value;
    public ActionSO actionValue;
}

[Serializable]
public enum EnemyActionRequirementType {
    PlayerDistance,
    PlayerHealth,
    EnemyHealth,
    TimeSinceLastPlay,
    PreviousActionWas
}

[Serializable]
public enum Comparison {
    None,
    Equal,
    GreaterThan,
    GreaterThanOrEqual,
    LessThan, 
    LessThanOrEqual
}

[DefaultExecutionOrder(-10)]
public class EnemyActionKit : MonoBehaviour//replaces enemyAttacker
{
    [SerializeField] EnemyActionRequest[] actionRequests;

    CharacterData cData;
    ActionQueuer actionQueuer;
    EnemyControllerNew eController;

    private void Awake() {
        cData = GetComponent<CharacterData>();
        actionQueuer = GetComponent<ActionQueuer>();
        eController = GetComponent<EnemyControllerNew>();

        for (int i=0; i<actionRequests.Length; i++) {
            EnemyActionRequest actionRequest = actionRequests[i];
            actionRequest.lastPlayedTime = 0;
            actionRequest.StartRest += SetControllerRestTimer;
        }
    }

    //called by enemyController. Goes through every actionRequest and queues the one with the highest priority that meets its requirements
    public void TryQueueAction() {
        int highestPrio = -1;
        EnemyActionRequest requestToQueue = null;

        foreach (EnemyActionRequest request in actionRequests) {
            if (request.priority > highestPrio && ResolveRequest(request)) {
                highestPrio = request.priority;
                requestToQueue = request;
            }
        }

        if (requestToQueue != null) {
            actionQueuer.QueueAction(
                requestToQueue.action, 
                requestToQueue.SetRestTimer, 
                requestToQueue.UpdateLastPlayedTime, //updates the lastPlayedTime of the request when the action starts playing
                highestPrio, 
                true//true to update queueTime of existing actionInstance instead of creating new instance every call
            );
        }
    }

    private void SetControllerRestTimer(float restDuration) {
        if (restDuration > 0) {
            eController.StartRest(restDuration);
            actionQueuer.ClearActions();
        }
    }

    //Checks if a request meets all of its requirements.
    private bool ResolveRequest(EnemyActionRequest request) {
        ActionRequirement[] requirements = request.requirements;
        foreach (ActionRequirement requirement in requirements) {
            if (!ResolveRequirement(requirement, request)) {
                return false;
            }
        }
        return true;
    }

    //Checks if a single requirement is met.
    private bool ResolveRequirement(ActionRequirement requirement, EnemyActionRequest request) {
        switch (requirement.requirementType) {
            case EnemyActionRequirementType.PlayerDistance:
                float dist = ((Vector2)(transform.position - PersistentPlayer.Instance.transform.position)).magnitude;
                return MakeComparison(dist, requirement.value, requirement.comparison);
            case EnemyActionRequirementType.PlayerHealth:
                float playerHealth = PersistentPlayer.playerDataInstance.currHP;
                return MakeComparison(playerHealth, requirement.value, requirement.comparison);
            case EnemyActionRequirementType.EnemyHealth:
                float enemyHealth = cData.currHP;
                return MakeComparison(enemyHealth, requirement.value, requirement.comparison);
            case EnemyActionRequirementType.TimeSinceLastPlay:
                float timeSinceLastPlay = Time.time - request.lastPlayedTime;
                return MakeComparison(timeSinceLastPlay, requirement.value, requirement.comparison);
            case EnemyActionRequirementType.PreviousActionWas:
                if (cData.currentAction == null)
                    return false;
                return requirement.actionValue == cData.currentAction.actionSO;
            default:
                return false;
        }
    }

    private bool MakeComparison(float a, float b, Comparison comparison) {
        switch (comparison) {
            case Comparison.None:
                Debug.LogError("Cant make a comparison");
                return false;
            case Comparison.Equal:
                return a == b;
            case Comparison.GreaterThan:
                return a > b;
            case Comparison.GreaterThanOrEqual:
                return a >= b;
            case Comparison.LessThan:
                return a < b;    
            case Comparison.LessThanOrEqual:
                return a <= b;
            default:
                return false;
        }
    }
}
