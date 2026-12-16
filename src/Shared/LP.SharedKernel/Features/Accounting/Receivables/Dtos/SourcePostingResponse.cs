namespace LP.SharedKernel.Features.Accounting.Receivables.Dtos;

/// <summary>Kind is Sale, SaleReturn or ProviderSettlement; Status is Pending, Posted or Failed.</summary>
public sealed record SourcePostingResponse(Guid Id, string Kind, string Reference, DateOnly TransactionDate, DateTimeOffset RecordedAt,
    decimal Total, string Status, string? StatusReason, int Attempts, DateTimeOffset? LastAttemptAt, Guid? JournalId);
