using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BossHealthBarUI : MonoBehaviour
{
    public static BossHealthBarUI instance;

    [SerializeField] Image fillImage;
    [SerializeField] TextMeshProUGUI bossNameText;
    [SerializeField] CanvasGroup canvasGroup;
    [Space]
    [SerializeField] float fadeTime = 1f;

    CharacterData cData;

    Coroutine fadeCoroutine;

    private void Awake() {
        instance = this;
        canvasGroup.alpha = 0;
    }

    private void Update() {
        if (cData == null) return;

        fillImage.fillAmount = cData.currHP / cData.maxHP;
    }

    public void SetBossData(CharacterData cData) {
        this.cData = cData;
        if(fadeCoroutine != null )
            StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(FadeCoroutine(true));
    }

    public void Hide(CharacterData cData) {
        if (this.cData == cData) {
            if (fadeCoroutine != null)
                StopCoroutine(fadeCoroutine);
            fadeCoroutine = StartCoroutine(FadeCoroutine(false));
        }
    }

    IEnumerator FadeCoroutine(bool fadeIn) {
        float fadeTimer = 0;

        while (fadeTimer < fadeTime) {
            fadeTimer += Time.deltaTime;
            if(fadeIn)
                canvasGroup.alpha = fadeTimer/fadeTime;
            else
                canvasGroup.alpha = (fadeTime-fadeTimer) / fadeTime;
            yield return new WaitForEndOfFrame();
        }
        if (fadeIn)
            canvasGroup.alpha = 1f;
        else
            canvasGroup.alpha = 0f;
    }

}
