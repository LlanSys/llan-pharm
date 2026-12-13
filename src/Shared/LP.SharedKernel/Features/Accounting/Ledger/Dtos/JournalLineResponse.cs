namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

public sealed record JournalLineResponse(int LineNumber, Guid AccountId, string AccountCode, string AccountName, Guid? BranchId,
    decimal Debit, decimal Credit, string? Narration);
