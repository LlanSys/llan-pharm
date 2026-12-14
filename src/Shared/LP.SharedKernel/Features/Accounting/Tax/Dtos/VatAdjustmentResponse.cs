namespace LP.SharedKernel.Features.Accounting.Tax.Dtos;

public sealed record VatAdjustmentResponse(Guid Id, Guid BookId, string Side, bool Increase, decimal Amount, Guid CounterAccountId,
    string CounterAccount, Guid? BranchId, DateOnly TransactionDate, string Reason, string Status, string CreatedBy,
    DateTimeOffset CreatedAt, string? PostedBy, DateTimeOffset? PostedAt, Guid? JournalId);
