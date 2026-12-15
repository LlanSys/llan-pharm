namespace LP.SharedKernel.Features.Accounting.Payables.Dtos;

/// <summary>
/// Kind is Invoice or CreditNote; Status is Draft, Posted or Discarded. Allocated and Open count posted payments and credit
/// notes only: for an invoice, what is settled and what is still owed; for a credit note, what is set against invoices and what
/// is left to use.
/// </summary>
public sealed record SupplierDocumentResponse(Guid Id, Guid BookId, Guid SupplierId, string Supplier, string Kind, string SupplierReference,
    string? EtimsInvoiceNumber, DateOnly DocumentDate, DateOnly DueDate, string Narration, Guid? OriginalDocumentId, string? OriginalReference,
    decimal NetAmount, decimal TaxAmount, decimal RecoverableTax, decimal Total, decimal Allocated, decimal Open, string Status,
    string CreatedBy, string CreatedByName, DateTimeOffset CreatedAt, string? PostedBy, string? PostedByName, DateTimeOffset? PostedAt, Guid? JournalId,
    IReadOnlyList<SupplierDocumentLineResponse> Lines);
