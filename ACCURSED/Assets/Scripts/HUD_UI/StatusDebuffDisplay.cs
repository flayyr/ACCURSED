using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class StatusDebuffDisplay : MonoBehaviour
{
    [Serializable]
    private class DebuffIcon
    {
        public BuffType debuff;
        public Sprite sprite;
        public Image image;
        [NonSerialized] public Coroutine animation;
    }

    [SerializeField] DebuffIcon[] debuffs;
    [SerializeField, Min(0)] float fadeDuration = 0.25f;
    [SerializeField, Min(0)] float displayDuration = 2f;
    [SerializeField] Button debugFrozenButton;
    [SerializeField, Min(0.01f)] float debugFreezeAmount = 10f;

    PlayerStatistics stats;
    PlayerData pData;

    private void Awake()
    {
        foreach (DebuffIcon debuff in debuffs)
        {
            debuff.image.sprite = debuff.sprite;
            SetAlpha(debuff.image, 0f);
        }
    }

    public void Initialize(PlayerStatistics playerStats)
    {
        if (stats != null)
            stats.OnDebuffApplied -= ShowDebuff;
        stats = playerStats;
        if (isActiveAndEnabled && stats != null)
            stats.OnDebuffApplied += ShowDebuff;
    }

    public void Initialize(PlayerData playerData)
    {
        if (pData != null)
            pData.OnDebuffApplied -= ShowDebuff;
        pData = playerData;
        if (isActiveAndEnabled && pData != null)
            pData.OnDebuffApplied += ShowDebuff;
    }

    private void OnEnable()
    {
        if (stats != null)
            stats.OnDebuffApplied += ShowDebuff;
        if (pData != null)
            pData.OnDebuffApplied += ShowDebuff;
        debugFrozenButton.onClick.AddListener(ApplyDebugFrozen);
    }

    private void OnDisable()
    {
        if (stats != null)
            stats.OnDebuffApplied -= ShowDebuff;
        if (pData != null)
            pData.OnDebuffApplied -= ShowDebuff;
        debugFrozenButton.onClick.RemoveListener(ApplyDebugFrozen);

        foreach (DebuffIcon debuff in debuffs)
        {
            if (debuff.animation != null)
                StopCoroutine(debuff.animation);
            debuff.animation = null;
            SetAlpha(debuff.image, 0f);
        }
    }

    private void ApplyDebugFrozen()
    {
        if (pData != null)
            pData.SetVitalityFreeze(debugFreezeAmount);
        else if (stats != null)
            stats.SetVitalityFreeze(debugFreezeAmount);
        else
            Debug.LogWarning("Cannot apply Frozen: the player has not been initialized.", this);
    }

    private void ShowDebuff(BuffType type)
    {
        foreach (DebuffIcon debuff in debuffs)
        {
            if (debuff.debuff != type)
                continue;

            if (debuff.animation != null)
                StopCoroutine(debuff.animation);
            debuff.animation = StartCoroutine(AnimateDebuff(debuff));
        }
    }

    private IEnumerator AnimateDebuff(DebuffIcon debuff)
    {
        yield return Fade(debuff.image, debuff.image.color.a, 1f);
        yield return new WaitForSeconds(displayDuration);
        yield return Fade(debuff.image, 1f, 0f);
        debuff.animation = null;
    }

    private IEnumerator Fade(Image image, float from, float to)
    {
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            SetAlpha(image, Mathf.Lerp(from, to, elapsed / fadeDuration));
            elapsed += Time.deltaTime;
            yield return null;
        }
        SetAlpha(image, to);
    }

    private static void SetAlpha(Image image, float alpha)
    {
        Color color = image.color;
        color.a = alpha;
        image.color = color;
    }
}
