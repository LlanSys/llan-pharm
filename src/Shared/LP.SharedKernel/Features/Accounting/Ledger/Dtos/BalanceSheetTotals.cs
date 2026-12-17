namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

/// <summary>
/// Difference is assets less liabilities and equity: zero for the legal owner, and what is kept without a branch in a branch view.
/// </summary>
public sealed record BalanceSheetTotals(decimal Assets, decimal Liabilities, decimal Equity)
{
    public decimal Difference => Assets - Liabilities - Equity;
}
