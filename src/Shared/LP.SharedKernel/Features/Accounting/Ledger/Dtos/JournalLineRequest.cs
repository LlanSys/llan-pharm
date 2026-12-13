namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

public sealed record JournalLineRequest(Guid AccountId, Guid? BranchId, decimal Debit, decimal Credit, string? Narration);
