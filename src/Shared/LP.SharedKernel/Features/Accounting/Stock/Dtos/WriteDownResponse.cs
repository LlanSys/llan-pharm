namespace LP.SharedKernel.Features.Accounting.Stock.Dtos;

public sealed record WriteDownResponse(Guid Id, Guid BookId, Guid BranchId, Guid ProductId, string Product, decimal Amount,
    DateOnly TransactionDate, string Reason, string Status, string CreatedBy, DateTimeOffset CreatedAt, string? PostedBy,
    DateTimeOffset? PostedAt, Guid? JournalId);
