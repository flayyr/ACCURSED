using UnityEngine;
using UnityEngine.UI;

public class HealthDisplay : MonoBehaviour
{
    [SerializeField] Image hpImage;
    [SerializeField] Sprite[] hpSprites;
    [SerializeField] Image vitalityImage;
    [SerializeField] Image vitalityFreezeImage;
    [SerializeField] Image[] healChargeImages;
    [SerializeField] StatusDebuffDisplay debuffDisplay;

    PlayerData pData;
    public void Initialize(PlayerData data) {
        pData = data;
        debuffDisplay.Initialize(data);
        OnEnable();
        UpdateHealthDisplay();
        UpdateVitalityDisplay();
        UpdateHealChargeDisplay();
    }

    private void OnEnable()
    {
        if (pData != null) {
            pData.OnHealthUpdate += UpdateHealthDisplay;
            pData.OnVitalityUpdate += UpdateVitalityDisplay;
            pData.OnHealChargeUpdate += UpdateHealChargeDisplay;
        }
    }

    private void OnDisable()
    {
        if (pData != null) {
            pData.OnHealthUpdate -= UpdateHealthDisplay;
            pData.OnVitalityUpdate -= UpdateVitalityDisplay;
            pData.OnHealChargeUpdate -= UpdateHealChargeDisplay;
        }
    }

    private void UpdateHealthDisplay()
    {
        if (pData != null) {
            if (pData.currHP >= 2) {
                hpImage.sprite = hpSprites[2];
            } else if (pData.currHP > 0) {
                hpImage.sprite = hpSprites[1];
            } else {
                hpImage.sprite = hpSprites[0];
            }
        }
    }

    private void UpdateVitalityDisplay()
    {
        if (pData != null) {
            vitalityImage.fillAmount = pData.currentVitality / pData.maxVitality;
            vitalityFreezeImage.fillAmount = pData.currentVitalityFreeze / pData.totalVitalityFreeze;
        }
    }

    private void UpdateHealChargeDisplay()
    {
        int healCharges = 0;
        if (pData != null)
            healCharges = pData.currentHealCharge;

        int visibleHealCharges = Mathf.Clamp(healCharges, 0, healChargeImages.Length);
        for (int i = 0; i < healChargeImages.Length; i++)
            healChargeImages[i].gameObject.SetActive(i < visibleHealCharges);
    }

}
