using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class CombatHUD : MonoBehaviour
{
    [SerializeField] CanvasGroup canvasGroup;
    [SerializeField] float idleTimeBeforeFade = 5f;
    [SerializeField] float fadeOutTime = 0.5f;
    [SerializeField] float fadeInTime = 0.1f;
    [Space]
    [SerializeField] AbilityUIDisplay vestigeUI;
    [SerializeField] AbilityUIDisplay remembranceUI;
    [SerializeField] HealthDisplay healthUI;

    PlayerData pData;
    PlayerActionKit pActionKit;


    bool showing = true;

    float currentShowingTime = 0;

    Coroutine currFade;

    private void Start()
    {
        canvasGroup.alpha = 1f;
        currentShowingTime = 0;

        pData = PersistentPlayer.Instance.gameObject.GetComponent<PlayerData>();
        pActionKit = PersistentPlayer.Instance.gameObject.GetComponent<PlayerActionKit>();

        if (pData != null) {
            pData.OnHealChargeUpdate += Show;
            pData.OnHealthUpdate += Show;
            pData.OnVitalityUpdate += Show;

            healthUI.Initialize(pData);
        }

        if (pActionKit != null) {
            pActionKit.OnAbilityUsed += Show;
            pActionKit.InitializeUI(vestigeUI, remembranceUI);
        }
    }

    private void OnDisable()
    {
        if (pData != null) {
            pData.OnHealChargeUpdate -= Show;
            pData.OnHealthUpdate -= Show;
            pData.OnVitalityUpdate -= Show;
        }
        if (pActionKit != null) {
            pActionKit.OnAbilityUsed -= Show;
        }
    }

    private void OnEnable()
    {
        
        if (pData != null) {
            pData.OnHealChargeUpdate += Show;
            pData.OnHealthUpdate += Show;
            pData.OnVitalityUpdate += Show;
        }
        if (pActionKit != null) {
            pActionKit.OnAbilityUsed += Show;
        }
    }

    private void Update() {
        if (IsBlockedByUI())
        {
            if (currFade != null)
                StopCoroutine(currFade);
            currFade = null;
            showing = false;
            currentShowingTime = 0f;
            canvasGroup.alpha = 0f;
            return;
        }

        if (showing && pData.pursuingEnemyCount <= 0) {
            currentShowingTime += Time.deltaTime;
            if (currentShowingTime > idleTimeBeforeFade) {
                if (currFade != null)
                    StopCoroutine(currFade);
                currFade = StartCoroutine(Fade(1, 0, fadeOutTime));
                showing = false;
            }
        }

        if (Input.GetKeyDown(KeyCode.Tab) || SettingsControllerBindingManager.WasPressed(SettingsKeybindAction.HUD) || !showing && pData.pursuingEnemyCount > 0)
        {
            Show();
        }
    }

    public void Show()
    {
        currentShowingTime = 0;
        if (IsBlockedByUI())
        {
            if (currFade != null)
                StopCoroutine(currFade);
            currFade = null;
            showing = false;
            canvasGroup.alpha = 0f;
            return;
        }

        if(showing)
            return;

        showing = true;
        currentShowingTime = 0;
        if (currFade != null)
            StopCoroutine(currFade);
        currFade = StartCoroutine(Fade(0, 1, fadeInTime));
    }

    private static bool IsBlockedByUI()
    {
        return GlobalUIController.Coordinated && GlobalUIController.Instance.HasScreens;
    }

    IEnumerator Fade(float from, float to, float fadeTime)
    {
        float t = 0;
        while (t<fadeTime)
        {
            canvasGroup.alpha = Mathf.Lerp(from, to, t/fadeTime);

            t += Time.deltaTime;
            yield return new WaitForEndOfFrame();
        }
        canvasGroup.alpha = to;
    }
}
