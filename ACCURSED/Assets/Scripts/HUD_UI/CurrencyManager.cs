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

    public static void AddCurrency(int amount)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Currency to add must be positive.");

        Balance = checked(Balance + amount);
        BalanceChanged?.Invoke(Balance);
    }

    public static void SubtractCurrency(int amount)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Currency to subtract must be positive.");

        if (amount > Balance)
            throw new InvalidOperationException("Cannot subtract more currency than the current balance.");

        Balance = checked(Balance - amount);
        BalanceChanged?.Invoke(Balance);
    }
}
