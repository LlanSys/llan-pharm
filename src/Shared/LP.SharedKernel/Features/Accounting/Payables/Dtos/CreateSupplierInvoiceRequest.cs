namespace LP.SharedKernel.Features.Accounting.Payables.Dtos;

/// <summary>DueDate is optional: the supplier's payment terms set it when it is empty.</summary>
public sealed record CreateSupplierInvoiceRequest(Guid BookId, Guid SupplierId, string SupplierReference, string? EtimsInvoiceNumber,
    DateOnly InvoiceDate, DateOnly? DueDate, string Narration, IReadOnlyList<SupplierDocumentLineRequest> Lines);
