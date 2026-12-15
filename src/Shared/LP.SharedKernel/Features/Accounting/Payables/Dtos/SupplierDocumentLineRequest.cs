namespace LP.SharedKernel.Features.Accounting.Payables.Dtos;

/// <summary>NetAmount excludes tax. Every line names its tax code; the input tax is worked out from the rate in force.</summary>
public sealed record SupplierDocumentLineRequest(Guid AccountId, Guid? BranchId, string Description, decimal NetAmount, Guid TaxCodeId);
