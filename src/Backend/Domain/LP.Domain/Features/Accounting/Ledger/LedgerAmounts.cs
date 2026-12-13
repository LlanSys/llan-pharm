namespace LP.Domain.Features.Accounting.Ledger;

public static class LedgerAmounts
{
    public const decimal Maximum = 9_999_999_999_999_999.99m;

    /// <summary>Ledger amounts are positive with at most two decimal places.</summary>
    public static bool IsValid(decimal amount)
    {
        return amount >= 0 && amount <= Maximum && decimal.Round(amount, 2) == amount;
    }
}
