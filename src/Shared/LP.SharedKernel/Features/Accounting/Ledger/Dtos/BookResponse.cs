namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

public sealed record BookResponse(Guid Id, Guid LegalOwnerId, string Code, string Name, string Currency, long LastJournalNumber);
