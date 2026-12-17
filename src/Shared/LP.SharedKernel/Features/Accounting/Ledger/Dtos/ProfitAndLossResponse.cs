namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

/// <summary>
/// Profit and loss of one period beside the period before, and the year to date beside the same periods of the year before. The
/// year-end closing journal is left out. NotInBranch is the profit on lines without a branch, which a branch view omits.
/// </summary>
public sealed record ProfitAndLossResponse(Guid BookId, int Year, int PeriodNumber, DateOnly From, DateOnly To, Guid? BranchId,
    IReadOnlyList<ProfitAndLossRow> Rows, ProfitFigures Income, ProfitFigures CostOfSales, ProfitFigures GrossProfit,
    ProfitFigures OperatingExpenses, ProfitFigures NetProfit, ProfitFigures? NotInBranch, ReportCutoffResponse Cutoff);
