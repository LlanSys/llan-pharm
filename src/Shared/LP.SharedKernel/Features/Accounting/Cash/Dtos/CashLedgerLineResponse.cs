namespace LP.SharedKernel.Features.Accounting.Cash.Dtos;

/// <summary>A posted ledger line on a cash account. Money in (a debit) is positive.</summary>
public sealed record CashLedgerLineResponse(Guid Id, Guid JournalId, long? JournalNumber, DateOnly Date, string Narration, string SourceKind, decimal Amount);
