using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CurrencyDisplay : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI balanceText;
    [SerializeField] Button debugButton;

    private void OnEnable()
    {
        CurrencyManager.BalanceChanged += UpdateBalance;
        debugButton.onClick.AddListener(AddDebugCurrency);
        UpdateBalance(CurrencyManager.Balance);
    }

    private void OnDisable()
    {
        CurrencyManager.BalanceChanged -= UpdateBalance;
        debugButton.onClick.RemoveListener(AddDebugCurrency);
    }

    private void UpdateBalance(int balance)
    {
        balanceText.text = balance.ToString();
    }

    private void AddDebugCurrency()
    {
        CurrencyManager.AddCurrency(1);
    }
}
