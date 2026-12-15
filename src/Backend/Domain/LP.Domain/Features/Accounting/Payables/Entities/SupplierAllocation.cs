using System.Diagnostics.CodeAnalysis;
using LP.Domain.Features.Accounting.Payables.Enums;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Payables.Entities;

/// <summary>
/// Part of a payment or credit note set against one invoice of the same supplier. Allocations live in the subledger only: the
/// ledger already holds the payment and the credit note on the payables account. An allocation counts only once its source
/// is posted; one planned on a draft payment waits for that payment. Allocations are never edited or deleted.
/// </summary>
public sealed class SupplierAllocation : BaseEntity
{
    private SupplierAllocation()
    {
    }

    [SetsRequiredMembers]
    public SupplierAllocation(Guid bookId, Guid supplierId, Guid invoiceId, AllocationSource source, Guid sourceId, decimal amount,
        DateOnly effectiveDate, string actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "An allocation is a positive amount.");
        }

        BookId = bookId;
        SupplierId = supplierId;
        InvoiceId = invoiceId;
        Source = source;
        SourceId = sourceId;
        Amount = amount;
        EffectiveDate = effectiveDate;
        CreatedBy = actor;
    }

    public Guid BookId { get; private set; }
    public Guid SupplierId { get; private set; }
    public Guid InvoiceId { get; private set; }
    public AllocationSource Source { get; private set; }

    /// <summary>The payment or credit note that settles the invoice.</summary>
    public Guid SourceId { get; private set; }

    public decimal Amount { get; private set; }

    /// <summary>The date the invoice counts as settled by this amount in ageing and statements.</summary>
    public DateOnly EffectiveDate { get; private set; }
}
