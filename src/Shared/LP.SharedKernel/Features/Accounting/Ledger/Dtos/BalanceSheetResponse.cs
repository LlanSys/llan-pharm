namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

/// <summary>Balances on a date beside those at the end of the year before.</summary>
public sealed record BalanceSheetResponse(Guid BookId, DateOnly AsAt, DateOnly ComparativeAsAt, Guid? BranchId, IReadOnlyList<BalanceSheetRow> Rows,
    BalanceSheetTotals Totals, BalanceSheetTotals Comparative, ReportCutoffResponse Cutoff);
