namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

public sealed record TrialBalanceResponse(Guid BookId, DateOnly From, DateOnly To, Guid? BranchId, IReadOnlyList<TrialBalanceRow> Rows,
    decimal TotalClosingDebit, decimal TotalClosingCredit, bool BeforeYearEndClose, ReportCutoffResponse Cutoff);
