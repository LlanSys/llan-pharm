namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

public sealed record CreateJournalRequest(Guid BookId, string Kind, DateOnly TransactionDate, bool IsAdjustment, string Narration,
    IReadOnlyList<JournalLineRequest> Lines);
