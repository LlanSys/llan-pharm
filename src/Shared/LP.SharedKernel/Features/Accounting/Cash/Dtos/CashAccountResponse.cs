namespace LP.SharedKernel.Features.Accounting.Cash.Dtos;

/// <summary>A registered cash account with its ledger balance, and its statement balance and unmatched lines when it has statements.</summary>
public sealed record CashAccountResponse(Guid Id, Guid BookId, Guid AccountId, string Account, Guid? BranchId, string Kind, string Name,
    string? AccountNumber, StatementLayoutDto? Layout, bool IsActive, decimal LedgerBalance, DateOnly? StatementDate, decimal? StatementBalance,
    int UnmatchedStatementLines);
