using MoreMountains.Feedbacks;
using System;
using System.Collections;
using UnityEngine;

[DefaultExecutionOrder(10)]
public class TutorialPlatformScript : MonoBehaviour
{
    public Action OnPlatformLowered;

    [SerializeField] float lowerYLevel;
    [SerializeField] Transform playerSnapPosition;
    [Space]
    [SerializeField] float loweringSpeed;
    [SerializeField] float fadeDuration;
    [SerializeField] float loweringDelay;
    [SerializeField] float cameraSize;
    [Space]
    [SerializeField] EnemyDeath[] enemies;
    [SerializeField] AbilityTriggeredSwitch statue;
    [SerializeField] AspectObject aspect;
    [Space]
    [SerializeField] ScreenFadeOverlay screenFadePrefab;
    [SerializeField] Collider2D platformCollider;
    [SerializeField] MMF_Player loweringFeedback;
    [SerializeField] MMF_Player endFeedback;
    int numEnemies;

    public bool lowered = false;

    private void Awake()
    {
        numEnemies = enemies.Length;
        for (int i = 0; i < enemies.Length; i++)
        {
            enemies[i].OnCharacterDead += DecrementEnemies;
        }

        aspect.ResetPosition();

        if (SavesManager.Instance.TryLoadData("TutorialPlatformIsLowered", out lowered)) {
            if (lowered) {
                StartLowered();
            }
        }

        statue.OnStateChanged += CheckLowerRequirements;
    }

    void DecrementEnemies(CharacterDeath enemy)
    {
        numEnemies--;
        enemy.OnCharacterDead -= DecrementEnemies;

        CheckLowerRequirements();
    }

    void CheckLowerRequirements() {
        if (lowered)
            return;
        if (numEnemies > 0)
            return;
        if (!statue.IsActivated)
            return;

        StartCoroutine(LowerPlatform());
    }

    void StartLowered() {
        Vector3 moveAmount = new Vector3(0f, lowerYLevel - transform.localPosition.y, 0f);
        transform.position += moveAmount;
        PersistentPlayer.playerDataInstance.transform.position += moveAmount;
        aspect.Move(moveAmount);
        platformCollider.enabled = false;

        foreach (CharacterDeath enemy in enemies) {
            enemy.Die();
        }

        lowered = true;
        OnPlatformLowered?.Invoke();
    }

    IEnumerator LowerPlatform()
    {
        yield return new WaitForSeconds(loweringDelay);


        PlayerData pData = PersistentPlayer.playerDataInstance;
        //fade to black
        ScreenFadeOverlay screenFade = Instantiate(screenFadePrefab);
        yield return screenFade.FadeToBlack(fadeDuration);

        //teleport player to position and fade from black
        CameraFollowWithMapEdges.Instance.SetTarget(playerSnapPosition);
        CameraFollowWithMapEdges.Instance.SetCameraSize(cameraSize);
        CullManager.instance.SetCullDist(3);

        pData.SetControlEnabled(false);


        yield return new WaitForSeconds(fadeDuration);
        yield return screenFade.FadeFromBlack(fadeDuration);

        //lower platform and all objects
        loweringFeedback.PlayFeedbacks();

        while(transform.localPosition.y > lowerYLevel)
        {
            Vector3 moveAmount = -Vector3.up * loweringSpeed * Time.deltaTime;
            transform.position += moveAmount;
            pData.transform.position += moveAmount;
            aspect.Move(moveAmount);
            yield return new WaitForEndOfFrame();
        }
        transform.localPosition = new Vector3(transform.localPosition.x, lowerYLevel, transform.localPosition.z);
        loweringFeedback.StopFeedbacks();
        endFeedback.PlayFeedbacks();

        yield return screenFade.FadeToBlack(fadeDuration);

        CameraFollowWithMapEdges.Instance.ResetTargetToPlayer();
        CameraFollowWithMapEdges.Instance.ResetCameraSize();
        CullManager.instance.ResetCullDist();

        yield return new WaitForSeconds(fadeDuration);
        yield return screenFade.FadeFromBlack(fadeDuration);

        //pData.SetState(PlayerControlState.Normal);
        pData.SetControlEnabled(true);
        platformCollider.enabled = false;

        Destroy(screenFade.gameObject);

        lowered = true;
        SavesManager.Instance.AddData("TutorialPlatformIsLowered", lowered);
        OnPlatformLowered?.Invoke();
    }

    //private void OnDisable()
    //{
    //    //aspect.ResetPosition();
    //}


}
