using System.Diagnostics.CodeAnalysis;
using LP.Domain.Features.Accounting.Payables.Enums;
using LP.Domain.Features.Accounting.Tax;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Payables.Entities;

/// <summary>
/// A supplier invoice or credit note for expenses. One person prepares it and another posts it: Dr expense lines, Dr VAT input
/// for claimable tax, Cr the supplier's payables account (a credit note the reverse). A credit note always points at the invoice
/// it corrects, and that invoice is never altered (AT-PUR-06). Stock invoices arrive with goods receipts in M12.
/// </summary>
public sealed class SupplierDocument : BaseEntity
{
    private readonly List<SupplierDocumentLine> _lines = [];

    private SupplierDocument()
    {
    }

    [SetsRequiredMembers]
    public SupplierDocument(Guid bookId, Guid supplierId, SupplierDocumentKind kind, string supplierReference, string? etimsInvoiceNumber,
        DateOnly documentDate, DateOnly dueDate, string narration, Guid? originalDocumentId, string actor)
    {
        ArgumentNullException.ThrowIfNull(supplierReference);
        ArgumentNullException.ThrowIfNull(narration);
        ArgumentNullException.ThrowIfNull(actor);

        if ((kind == SupplierDocumentKind.CreditNote) != originalDocumentId.HasValue)
        {
            throw new ArgumentException("A credit note, and only a credit note, points at its original invoice.", nameof(originalDocumentId));
        }

        BookId = bookId;
        SupplierId = supplierId;
        Kind = kind;
        SupplierReference = supplierReference.Trim();
        EtimsInvoiceNumber = string.IsNullOrWhiteSpace(etimsInvoiceNumber) ? null : etimsInvoiceNumber.Trim();
        DocumentDate = documentDate;
        DueDate = dueDate < documentDate ? documentDate : dueDate;
        Narration = narration.Trim();
        OriginalDocumentId = originalDocumentId;
        CreatedBy = actor;
    }

    public Guid BookId { get; private set; }
    public Guid SupplierId { get; private set; }
    public SupplierDocumentKind Kind { get; private set; }

    /// <summary>The supplier's own invoice or credit note number, unique per supplier and kind among live documents.</summary>
    public string SupplierReference { get; private set; } = "";

    /// <summary>The supplier's eTIMS invoice number. Input VAT can only be claimed on an invoice that has one.</summary>
    public string? EtimsInvoiceNumber { get; private set; }

    public DateOnly DocumentDate { get; private set; }
    public DateOnly DueDate { get; private set; }
    public string Narration { get; private set; } = "";
    public Guid? OriginalDocumentId { get; private set; }
    public decimal NetAmount { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal RecoverableTax { get; private set; }
    public decimal Total { get; private set; }
    public PayablesStatus Status { get; private set; } = PayablesStatus.Draft;
    public Guid? JournalId { get; private set; }
    public DateTimeOffset? PostedAt { get; private set; }
    public string? PostedBy { get; private set; }
    public DateTimeOffset? DiscardedAt { get; private set; }
    public string? DiscardedBy { get; private set; }

    public IReadOnlyCollection<SupplierDocumentLine> Lines => _lines;

    public void AddLine(Guid accountId, Guid? branchId, string description, TaxSnapshot tax)
    {
        if (Status != PayablesStatus.Draft)
        {
            throw new InvalidOperationException("Only a draft supplier document can change.");
        }

        var line = new SupplierDocumentLine(Id, _lines.Count + 1, accountId, branchId, description, tax, CreatedBy) { TenantId = TenantId };
        _lines.Add(line);
        NetAmount += line.NetAmount;
        TaxAmount += line.TaxAmount;
        RecoverableTax += line.TaxRecoverable ? line.TaxAmount : 0m;
        Total += line.Gross;
    }

    public bool CanPost(string actor)
    {
        return Status == PayablesStatus.Draft && !string.IsNullOrWhiteSpace(actor) && actor != CreatedBy;
    }

    public void MarkPosted(Guid journalId, string actor, DateTimeOffset now)
    {
        if (!CanPost(actor))
        {
            throw new InvalidOperationException("Only a draft prepared by someone else can be posted.");
        }

        Status = PayablesStatus.Posted;
        JournalId = journalId;
        PostedAt = now;
        PostedBy = actor;
        SetUpdatedInfo(actor, now);
    }

    public bool Discard(string actor, DateTimeOffset now)
    {
        if (Status != PayablesStatus.Draft)
        {
            return false;
        }

        Status = PayablesStatus.Discarded;
        DiscardedAt = now;
        DiscardedBy = actor;
        SetUpdatedInfo(actor, now);
        return true;
    }
}
