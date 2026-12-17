namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

/// <summary>
/// What stands in the way of closing a period now. For period 13 it covers the whole year and shows the profit that will move to
/// retained earnings.
/// </summary>
public sealed record CloseChecklistResponse(Guid PeriodId, int Year, int Number, IReadOnlyList<CloseCheckResponse> Checks, bool IsReady,
    bool CanOverride, decimal? YearProfit);
