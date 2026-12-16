namespace LP.SharedKernel.Features.Accounting.Receivables.Dtos;

/// <summary>
/// Kind is Invoice or CreditNote. For an invoice, Allocated is what is settled and Open what is still owed; for a credit note, what
/// is set against invoices and what is left to use.
/// </summary>
public sealed record CustomerDocumentResponse(Guid Id, Guid BookId, Guid CustomerId, string Customer, string Kind, string Reference,
    DateOnly DocumentDate, DateOnly DueDate, DateOnly PostingDate, Guid? OriginalDocumentId, string? OriginalReference, decimal Total,
    decimal Allocated, decimal Open, Guid JournalId);
