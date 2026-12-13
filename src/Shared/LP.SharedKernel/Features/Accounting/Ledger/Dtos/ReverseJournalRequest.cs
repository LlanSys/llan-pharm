namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

public sealed record ReverseJournalRequest(DateOnly TransactionDate, string Reason);
