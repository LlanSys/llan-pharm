namespace LP.SharedKernel.Features.Accounting.Payables.Dtos;

/// <summary>Source is Payment or CreditNote. Applied is false while the payment it comes from is still a draft.</summary>
public sealed record SupplierAllocationResponse(Guid Id, Guid InvoiceId, string InvoiceReference, string Source, Guid SourceId,
    string SourceReference, decimal Amount, DateOnly EffectiveDate, bool Applied, string CreatedBy, DateTimeOffset CreatedAt);
