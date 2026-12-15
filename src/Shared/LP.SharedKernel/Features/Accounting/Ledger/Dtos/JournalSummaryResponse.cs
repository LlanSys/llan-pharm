namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

public sealed record JournalSummaryResponse(Guid Id, long? Number, string SourceKind, string? SourceKey, DateOnly TransactionDate,
    DateOnly? PostingDate, string Status, string Narration, decimal Total, bool IsLate, bool IsAdjustment, string CreatedBy, string CreatedByName,
    string? PostedBy, string? PostedByName, Guid? ReversalOfId, Guid? ReversedById);
