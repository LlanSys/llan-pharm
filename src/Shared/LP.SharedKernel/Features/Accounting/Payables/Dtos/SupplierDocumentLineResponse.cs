namespace LP.SharedKernel.Features.Accounting.Payables.Dtos;

public sealed record SupplierDocumentLineResponse(int LineNumber, Guid AccountId, string Account, Guid? BranchId, string Description,
    decimal NetAmount, Guid TaxCodeId, string TaxCode, decimal TaxRatePercent, decimal TaxAmount, bool TaxRecoverable);
