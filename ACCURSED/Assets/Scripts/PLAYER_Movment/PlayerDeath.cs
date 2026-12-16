using System;
using UnityEngine;

public class PlayerDeath : CharacterDeath
{
    public Action OnDeath;
    public Action OnReviveAnimStarted;
    public Action OnReviveAnimFinished;

    [SerializeField] AspectSO respawnAspect;
    [SerializeField] float deathWaitBeforeFadeTime;
    [SerializeField] Collider2D[] colliders;
    [SerializeField] AnimationClip reviveClip;

    PlayerData pData;
    CharacterAnimatorNew cAnimator;

    private void Awake() {
        pData = GetComponent<PlayerData>();
        cAnimator = GetComponent<CharacterAnimatorNew>();
    }

    public void SetRespawnAspect(AspectSO aspect)
    {
        respawnAspect = aspect;
    }

    public override void Die()
    {
        base.Die();
        //DEPRECATED_PlayerController playerController = GetComponent<DEPRECATED_PlayerController>();
        //if (playerController != null) {
        //    playerController.SetState(PlayerControlState.Disabled);
        //}

        pData.SetCurrDirection(Vector2.down);
        pData.SetControlEnabled(false);
        GetComponent<Rigidbody2D>().constraints = RigidbodyConstraints2D.FreezeAll;

        foreach (Collider2D collider in colliders)
            collider.enabled = false;


        OnDeath?.Invoke();
        cAnimator.SetDead(true);
        Invoke("StartRespawnTransition", deathWaitBeforeFadeTime);
    }

    public void StartRespawnTransition()
    {
        RoomTransitionManager.Instance.BeginTransition(respawnAspect.sceneName, ResetPlayerPosition, StartReviveAnimation, true);
    }

    private void ResetPlayerPosition() {
        transform.position = respawnAspect.position;
    }

    private void StartReviveAnimation()
    {
        OnReviveAnimStarted?.Invoke();
        cAnimator.SetDead(false);
        pData.Reset();
        Invoke("ResetPlayerStates", reviveClip.length);
    }

    private void ResetPlayerStates() {
        OnReviveAnimFinished?.Invoke();
        foreach (Collider2D collider in colliders)
            collider.enabled = true;
        //if(GetComponent<PlayerController>() != null)
        //    GetComponent<PlayerController>().SetState(PlayerControlState.Normal);
        //if (GetComponent<PlayerStatistics>() != null)
        //    GetComponent<PlayerStatistics>().Reset();

        pData.SetControlEnabled(true);

        GetComponent<Rigidbody2D>().constraints = RigidbodyConstraints2D.FreezeRotation;
    }
}
