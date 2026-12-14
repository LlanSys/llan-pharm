namespace LP.SharedKernel.Features.Accounting.Stock.Dtos;

public sealed record StockPostingResponse(Guid Id, Guid LegalOwnerId, string SourceKind, string Reference, string? ReasonCode,
    DateOnly TransactionDate, DateTimeOffset RecordedAt, string Status, string? StatusReason, int Attempts,
    DateTimeOffset? LastAttemptAt, decimal? Value, Guid? JournalId, IReadOnlyList<StockPostingLineResponse> Lines);
