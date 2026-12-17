using System;
using UnityEngine;

public static class CurrencyManager
{
    public static int Balance { get; private set; }
    public static event Action<int> BalanceChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetBalance()
    {
        Balance = 0;
        BalanceChanged?.Invoke(Balance);
    }

    public static bool AddCurrency(int amount)
    {
        if (amount <= 0)
        {
            Debug.Log($"Currency transaction failed: amount to add must be positive (received {amount}).");
            return false;
        }

        if (Balance > int.MaxValue - amount)
        {
            Debug.Log($"Currency transaction failed: adding {amount} would exceed the maximum balance.");
            return false;
        }

        Balance += amount;
        BalanceChanged?.Invoke(Balance);
        return true;
    }

    public static bool SubtractCurrency(int amount)
    {
        if (amount <= 0)
        {
            Debug.Log($"Currency transaction failed: amount to subtract must be positive (received {amount}).");
            return false;
        }

        if (amount > Balance)
        {
            Debug.Log($"Currency transaction failed: cannot subtract {amount} from a balance of {Balance}.");
            return false;
        }

        Balance -= amount;
        BalanceChanged?.Invoke(Balance);
        return true;
    }
}
