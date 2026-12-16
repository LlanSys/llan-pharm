using System.Diagnostics.CodeAnalysis;
using LP.Domain.Features.Accounting.Receivables.Enums;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Receivables.Entities;

/// <summary>
/// Part of a receipt, deposit or credit note set against one invoice of the same customer. It counts only once its source is
/// posted. Using a deposit also moves the amount from customer deposits to receivables, so that allocation has its own journal.
/// Allocations are never edited or deleted.
/// </summary>
public sealed class CustomerAllocation : BaseEntity
{
    private CustomerAllocation()
    {
    }

    [SetsRequiredMembers]
    public CustomerAllocation(Guid bookId, Guid customerId, Guid invoiceId, CustomerAllocationSource source, Guid sourceId, decimal amount,
        DateOnly effectiveDate, string actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "An allocation is a positive amount.");
        }

        BookId = bookId;
        CustomerId = customerId;
        InvoiceId = invoiceId;
        Source = source;
        SourceId = sourceId;
        Amount = amount;
        EffectiveDate = effectiveDate;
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
    public Guid InvoiceId
    {
        get; private set;
    }
    public CustomerAllocationSource Source
    {
        get; private set;
    }

    /// <summary>The receipt, deposit or credit note that settles the invoice.</summary>
    public Guid SourceId
    {
        get; private set;
    }

    public decimal Amount
    {
        get; private set;
    }

    /// <summary>The date the invoice counts as settled by this amount in ageing and statements.</summary>
    public DateOnly EffectiveDate
    {
        get; private set;
    }

    /// <summary>Set only when a deposit was used.</summary>
    public Guid? JournalId
    {
        get; private set;
    }

    public void MarkDepositUsed(Guid journalId)
    {
        JournalId = journalId;
    }
}
