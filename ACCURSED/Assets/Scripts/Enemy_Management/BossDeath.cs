using System.Collections;
using UnityEngine;

public class BossDeath : EnemyDeath
{
    [SerializeField] GameObject NPCGameObject;
    [SerializeField] ScreenFadeOverlay screenFadePrefab;

    public override void Die() {
        base.Die();
        QuestVarHolder.instance.questBools["boss_COTSdefeat"] = true;
        NPCGameObject.SetActive(true);
        NPCGameObject.transform.position = transform.position;
    }

    //IEnumerator AfterDeath() {
    //    yield return new WaitForSeconds(loweringDelay);


    //    PlayerData pData = PersistentPlayer.playerDataInstance;
    //    //fade to black
    //    ScreenFadeOverlay screenFade = Instantiate(screenFadePrefab);
    //    yield return screenFade.FadeToBlack(fadeDuration);

    //    //teleport player to position and fade from black
    //    CameraFollowWithMapEdges.Instance.SetTarget(playerSnapPosition);
    //    CameraFollowWithMapEdges.Instance.SetCameraSize(cameraSize);
    //    CullManager.instance.SetCullDist(3);

    //    pData.SetControlEnabled(false);


    //    yield return new WaitForSeconds(fadeDuration);
    //    yield return screenFade.FadeFromBlack(fadeDuration);

    //    //lower platform and all objects
    //    loweringFeedback.PlayFeedbacks();

    //    while (transform.localPosition.y > lowerYLevel) {
    //        Vector3 moveAmount = -Vector3.up * loweringSpeed * Time.deltaTime;
    //        transform.position += moveAmount;
    //        pData.transform.position += moveAmount;
    //        aspect.Move(moveAmount);
    //        yield return new WaitForEndOfFrame();
    //    }
    //    transform.localPosition = new Vector3(transform.localPosition.x, lowerYLevel, transform.localPosition.z);
    //    loweringFeedback.StopFeedbacks();
    //    endFeedback.PlayFeedbacks();

    //    yield return screenFade.FadeToBlack(fadeDuration);

    //    CameraFollowWithMapEdges.Instance.ResetTargetToPlayer();
    //    CameraFollowWithMapEdges.Instance.ResetCameraSize();
    //    CullManager.instance.ResetCullDist();

    //    yield return new WaitForSeconds(fadeDuration);
    //    yield return screenFade.FadeFromBlack(fadeDuration);

    //    //pData.SetState(PlayerControlState.Normal);
    //    pData.SetControlEnabled(true);
    //    platformCollider.enabled = false;

    //    Destroy(screenFade.gameObject);

    //    lowered = true;
    //    SavesManager.Instance.AddData("TutorialPlatformIsLowered", lowered);
    //    OnPlatformLowered?.Invoke();
    //}
}
