namespace LP.SharedKernel.Features.Accounting.Cash.Dtos;

public sealed record CashTransactionResponse(Guid Id, Guid BookId, string Kind, Guid CashAccountId, string CashAccount, Guid? ToCashAccountId,
    string? ToCashAccount, Guid? CounterAccountId, string? CounterAccount, Guid? CounterBranchId, DateOnly TransactionDate, string Reference,
    string Narration, decimal Amount, Guid? StatementLineId, string Status, string CreatedBy, string CreatedByName, DateTimeOffset CreatedAt,
    string? PostedBy, string? PostedByName, DateTimeOffset? PostedAt, Guid? JournalId);
