using System.Diagnostics.CodeAnalysis;
using LP.Domain.Features.Accounting.Payables.Enums;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Payables.Entities;

/// <summary>
/// A payment to a supplier from a bank, cash or M-Pesa account: Dr the supplier's payables account, Cr the paying account.
/// One person prepares it and another posts it. What is not allocated to invoices stays on the supplier as an advance.
/// </summary>
public sealed class SupplierPayment : BaseEntity
{
    private SupplierPayment()
    {
    }

    [SetsRequiredMembers]
    public SupplierPayment(Guid bookId, Guid supplierId, Guid paymentAccountId, Guid? branchId, DateOnly paymentDate, string reference,
        decimal amount, string actor)
    {
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(actor);
        BookId = bookId;
        SupplierId = supplierId;
        PaymentAccountId = paymentAccountId;
        BranchId = branchId;
        PaymentDate = paymentDate;
        Reference = reference.Trim();
        Amount = amount;
        CreatedBy = actor;
    }

    public Guid BookId { get; private set; }
    public Guid SupplierId { get; private set; }
    public Guid PaymentAccountId { get; private set; }
    public Guid? BranchId { get; private set; }
    public DateOnly PaymentDate { get; private set; }

    /// <summary>The bank transfer, cheque or M-Pesa transaction reference.</summary>
    public string Reference { get; private set; } = "";

    public decimal Amount { get; private set; }
    public PayablesStatus Status { get; private set; } = PayablesStatus.Draft;
    public Guid? JournalId { get; private set; }
    public DateTimeOffset? PostedAt { get; private set; }
    public string? PostedBy { get; private set; }
    public DateTimeOffset? DiscardedAt { get; private set; }
    public string? DiscardedBy { get; private set; }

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
