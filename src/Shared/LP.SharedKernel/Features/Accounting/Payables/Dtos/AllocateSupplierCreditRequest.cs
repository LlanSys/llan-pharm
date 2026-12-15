namespace LP.SharedKernel.Features.Accounting.Payables.Dtos;

/// <summary>Sets unused credit (a posted payment or credit note) against an open invoice of the same supplier.</summary>
public sealed record AllocateSupplierCreditRequest(Guid SourceId, Guid InvoiceId, decimal Amount, DateOnly Date);
