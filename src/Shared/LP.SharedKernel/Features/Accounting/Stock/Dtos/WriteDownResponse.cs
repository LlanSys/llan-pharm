namespace LP.SharedKernel.Features.Accounting.Stock.Dtos;

public sealed record WriteDownResponse(Guid Id, Guid BookId, Guid BranchId, Guid ProductId, string Product, decimal Amount,
    DateOnly TransactionDate, string Reason, string Status, string CreatedBy, string CreatedByName, DateTimeOffset CreatedAt, string? PostedBy, string? PostedByName,
    DateTimeOffset? PostedAt, Guid? JournalId);
