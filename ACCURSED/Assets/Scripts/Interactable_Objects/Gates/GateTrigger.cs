using System;
using UnityEngine;

public class GateTrigger : MonoBehaviour
{
    [SerializeField] AbilityTriggeredSwitch[] abilityStatues;
    [SerializeField] StatueStateController[] seeingStatues;
    [SerializeField] EnemyDeath[] enemies;
    [SerializeField] bool startActivated;
    [SerializeField] bool triggerOnlyDuringLoad;
    [Header("Triggerables")]
    [SerializeReference] Triggerable[] triggerables;
    private bool unlocked;

    private void Awake() {
        foreach (var statue in abilityStatues) {
            statue.OnStateChanged += StatueCheckOnLoad;
            statue.OnStateChangedFromInteraction += StatueCheckOnInteract;
        }

        foreach (var enemy in enemies) {
            enemy.OnCharacterDead += EnemyDeath;
        }

        foreach (var statue in seeingStatues) {
            statue.StateChanged += SeeingStatueChanged;
        }
    }

    private void Start() {
        unlocked = startActivated;
        foreach (var triggerable in triggerables) {
            triggerable.InitialState(startActivated);
        }
    }

    private void OnDestroy() {
        foreach (var statue in abilityStatues) {
            statue.OnStateChanged -= StatueCheckOnLoad;
            statue.OnStateChangedFromInteraction -= StatueCheckOnInteract;
        }
        foreach (var enemy in enemies) {
            enemy.OnCharacterDead -= EnemyDeath;
        }
        foreach (var statue in seeingStatues)
        {
            statue.StateChanged -= SeeingStatueChanged;
        }
    }

    private void SeeingStatueChanged(StatueVisionState state)
    {
        CheckOpen();
    }

    private void EnemyDeath(CharacterDeath cDeath) {
        CheckOpen();
    }

    void StatueCheckOnLoad() {
        CheckOpen();
    }

    void StatueCheckOnInteract() {
        CheckOpen(false);
    }

    private void CheckOpen(bool loading = true) {
        foreach (var statue in abilityStatues) {
            if (!statue.IsActivated) {
                SetActivated(false, loading);
                return;
            }
        }

        foreach (var enemy in enemies) {
            if (!enemy.IsDead()) {
                SetActivated(false, loading);
                return;
            }
        }

        foreach (var statue in seeingStatues)
        {
            if (!statue.IsSeeing)
            {
                SetActivated(false, loading);
                return;
            }
        }

        SetActivated(true, loading);
    }

    public void SetActivated(bool value, bool loading) {
        if (unlocked == value && !triggerOnlyDuringLoad)
            return;

        if (!triggerOnlyDuringLoad || !loading) {
            foreach (var trigger in triggerables) {
                trigger.Trigger(value);
            }
        }

        unlocked = value;
    }

    public bool isUnlocked() { return unlocked; }
}
