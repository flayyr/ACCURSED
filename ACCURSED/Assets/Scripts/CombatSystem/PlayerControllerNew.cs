using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerControllerNew : MonoBehaviour //replacing PlayerController
{
    #region References
    PlayerData pData;
    PlayerActionKit actionKit;
    #endregion

    public event Action InteractKeyPressed;

    Vector2 mouseScreenPos;
    Vector2 mouseWorldPos;
    bool keyboardWalkHeld;

    void Start() {
        RefrenceRetreival();
    }

    void RefrenceRetreival() {
        pData = GetComponent<PlayerData>();
        actionKit = GetComponent<PlayerActionKit>();
    }

    #region Movement
    //private void Update() {
    //    return;

    //    if (pData != null && pData.controlEnabled)
    //        pData.walkInput = keyboardWalkHeld || SettingsControllerBindingManager.IsHeld(SettingsKeybindAction.Walk);
    //}

    public void OnMove(InputValue value) {
        pData.SetMoveInputDirection(pData.controlEnabled ? value.Get<Vector2>().normalized : Vector2.zero);
    }
    public void OnWalk(InputValue value) {
        //return;
        //keyboardWalkHeld = value.isPressed;
    }
    public void OnSprint(InputValue value) {
        if (!pData.controlEnabled) return;

        pData.sprintInput = value.isPressed;
        //playerManager.SetSprintInput(value.isPressed);
    }

    public void OnDash(InputValue value) {
        if (!pData.controlEnabled) return;

        actionKit.CueDash();

        //if (playerManager.CueDash())
        //SetState(PlayerControlState.Normal);
    }
    #endregion

    #region Combat
    //aim currDirection to align with mouseDirection
    public void UpdateAimingDirection() {
        UpdateAimingDirection(false);
    }
    public void UpdateAimingDirection(bool ignoreIdle) {
        if (pData.isIdle || ignoreIdle) {
            UpdateMouseWorldPos();
            pData.SetCurrDirection( (mouseWorldPos - (Vector2)transform.position).normalized);
            pData.UpdateFacingDirection();
        }
    }

    public void OnAttack(InputValue value) {
        if (!pData.controlEnabled) return;

        UpdateAimingDirection();
        actionKit.CueAttack(value.isPressed);
        //basicAttacker.CueAttack(value.isPressed);
    }

    public void OnParry(InputValue value) {
        //if (state is not PlayerControlState.Normal) return;
        if (!pData.controlEnabled) return;

        UpdateAimingDirection();
        if (value.isPressed)
            actionKit.UseParry();
    }

    public void OnHeal(InputValue value) {
        //if (state is not PlayerControlState.Normal) return;
        if (!pData.controlEnabled) return;

        if (value.isPressed)
            actionKit.UseHeal(null);
    }

    public void OnVestige(InputValue value) {
        //if (state is not PlayerControlState.Normal) return;
        if (!pData.controlEnabled) return;

        if (value.isPressed)
            actionKit.CueVestige(UpdateAimingDirection);
    }

    public void OnRememberance(InputValue value) {
        //if (state is not PlayerControlState.Normal) return;
        if (!pData.controlEnabled) return;

        if (value.isPressed)
            actionKit.CueRemembrance(UpdateAimingDirection);
    }

    #endregion

    public void OnInteract(InputValue value) {
        //if (state is PlayerControlState.Disabled) return;
        if (GlobalUIController.Coordinated) return;
        if (!pData.controlEnabled) return;

        if (value.isPressed)
            InteractKeyPressed?.Invoke();
    }

    public void TriggerCoordinatedInteract(bool allowBlocked = false) {
        if (pData != null && (allowBlocked || pData.controlEnabled))
            InteractKeyPressed?.Invoke();
    }

    public void OnMousePosition(InputValue value) {
        mouseScreenPos = value.Get<Vector2>();
        UpdateMouseWorldPos();
    }

    private void UpdateMouseWorldPos()
    {
        mouseWorldPos = Camera.main.ScreenToWorldPoint(mouseScreenPos);
    }
}
