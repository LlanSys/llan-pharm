using System.Diagnostics.CodeAnalysis;
using LP.Domain.Features.Accounting.Receivables.Enums;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Receivables.Entities;

/// <summary>
/// What one customer owes from one sale (an invoice), or the part given back by a return (a credit note). Sales issue these and
/// the ledger records them when the sale posts, so there is one fiscal path and no draft. They never change.
/// </summary>
public sealed class CustomerDocument : BaseEntity
{
    private CustomerDocument()
    {
    }

    [SetsRequiredMembers]
    public CustomerDocument(Guid bookId, Guid customerId, CustomerDocumentKind kind, string saleKey, string reference, DateOnly documentDate,
        DateOnly dueDate, DateOnly postingDate, decimal total, Guid? originalDocumentId, Guid journalId, string actor)
    {
        ArgumentNullException.ThrowIfNull(saleKey);
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(actor);

        if ((kind == CustomerDocumentKind.CreditNote) != originalDocumentId.HasValue)
        {
            throw new ArgumentException("A credit note, and only a credit note, points at its original invoice.", nameof(originalDocumentId));
        }

        if (total <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(total), "A customer document is a positive amount.");
        }

        BookId = bookId;
        CustomerId = customerId;
        Kind = kind;
        SaleKey = saleKey.Trim();
        Reference = reference.Trim();
        DocumentDate = documentDate;
        DueDate = dueDate < documentDate ? documentDate : dueDate;
        PostingDate = postingDate;
        Total = total;
        OriginalDocumentId = originalDocumentId;
        JournalId = journalId;
        CreatedBy = actor;
    }

    public Guid BookId
    {
        get; private set;
    }
    public Guid CustomerId
    {
        get; private set;
    }
    public CustomerDocumentKind Kind
    {
        get; private set;
    }

    /// <summary>The key of the sale or return that issued this document.</summary>
    public string SaleKey { get; private set; } = "";

    /// <summary>The invoice or credit note number the sale printed.</summary>
    public string Reference { get; private set; } = "";

    public DateOnly DocumentDate
    {
        get; private set;
    }
    public DateOnly DueDate
    {
        get; private set;
    }

    /// <summary>When the ledger took it: later than the document date when the sale arrived after its period closed.</summary>
    public DateOnly PostingDate
    {
        get; private set;
    }

    public decimal Total
    {
        get; private set;
    }
    public Guid? OriginalDocumentId
    {
        get; private set;
    }
    public Guid JournalId
    {
        get; private set;
    }
}
