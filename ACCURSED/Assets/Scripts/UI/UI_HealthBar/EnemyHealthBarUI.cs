using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EnemyHealthBarUI : MonoBehaviour
{
    [SerializeField] Image fillImage;
    [SerializeField] CanvasGroup canvasGroup;
    [SerializeField] float fadeTime = 1f;

    [SerializeField] CharacterData startingCharacterData;

    CharacterData cData;

    Coroutine fadeCoroutine;

    protected virtual void Awake() {
        canvasGroup.alpha = 0;

        if(startingCharacterData != null) {
            SetEnemyData(startingCharacterData);
        }
    }

    private void Update() {
        if (cData == null) return;

        fillImage.fillAmount = cData.currHP / cData.maxHP;
    }

    public virtual void SetEnemyData(CharacterData cData) {
        this.cData = cData;
        if (fadeCoroutine != null)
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
            if (fadeIn)
                canvasGroup.alpha = fadeTimer / fadeTime;
            else
                canvasGroup.alpha = (fadeTime - fadeTimer) / fadeTime;
            yield return new WaitForEndOfFrame();
        }
        if (fadeIn)
            canvasGroup.alpha = 1f;
        else
            canvasGroup.alpha = 0f;
    }
}
