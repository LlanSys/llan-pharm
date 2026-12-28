namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

public sealed record JournalLineResponse(int LineNumber, Guid AccountId, string AccountCode, string AccountName, Guid? BranchId,
    decimal Debit, decimal Credit, string? Narration, string? TaxCode = null, string? TaxDirection = null, decimal? TaxRatePercent = null,
    decimal? TaxableAmount = null, decimal? TaxAmount = null, bool TaxInclusive = false);
