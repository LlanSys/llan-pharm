using LP.Domain.Features.Accounting.Ledger.Enums;

namespace LP.Domain.Features.Accounting.Ledger;

public static class AccountTypeRules
{
    /// <summary>Assets and expenses increase with debits; liabilities, equity and income increase with credits.</summary>
    public static bool IsDebitNormal(AccountType type)
    {
        return type is AccountType.Asset or AccountType.Expense;
    }

    /// <summary>Income and expense balances close to retained earnings at year end.</summary>
    public static bool IsProfitAndLoss(AccountType type)
    {
        return type is AccountType.Income or AccountType.Expense;
    }
}
