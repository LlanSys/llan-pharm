namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

public sealed record AccountLedgerRow(Guid JournalId, long Number, DateOnly PostingDate, DateOnly TransactionDate, string Narration,
    Guid? BranchId, decimal Debit, decimal Credit, decimal Balance);
