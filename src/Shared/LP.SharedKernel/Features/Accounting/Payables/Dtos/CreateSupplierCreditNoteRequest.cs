namespace LP.SharedKernel.Features.Accounting.Payables.Dtos;

/// <summary>A credit note corrects one posted invoice of the same supplier and is set against it when it posts.</summary>
public sealed record CreateSupplierCreditNoteRequest(Guid OriginalInvoiceId, string SupplierReference, string? EtimsInvoiceNumber,
    DateOnly CreditDate, string Narration, IReadOnlyList<SupplierDocumentLineRequest> Lines);
