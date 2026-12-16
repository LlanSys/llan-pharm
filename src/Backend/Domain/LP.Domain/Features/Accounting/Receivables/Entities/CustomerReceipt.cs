using System.Diagnostics.CodeAnalysis;
using LP.Domain.Features.Accounting.Receivables.Enums;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Receivables.Entities;

/// <summary>
/// Money received from a customer, or unused money given back. A receipt credits the customer's receivables account and what is
/// not allocated stays as credit; a deposit credits the customer deposits liability until it is used; a refund reverses either for
/// an amount still unused. One person prepares it and another posts it.
/// </summary>
public sealed class CustomerReceipt : BaseEntity
{
    private CustomerReceipt()
    {
    }

    [SetsRequiredMembers]
    public CustomerReceipt(Guid bookId, Guid customerId, CustomerReceiptKind kind, Guid moneyAccountId, Guid? branchId, Guid creditAccountId,
        DateOnly receiptDate, string reference, decimal amount, Guid? refundOfId, string actor)
    {
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(actor);

        if ((kind == CustomerReceiptKind.Refund) != refundOfId.HasValue)
        {
            throw new ArgumentException("A refund, and only a refund, points at the receipt it gives back.", nameof(refundOfId));
        }

        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "A receipt is a positive amount.");
        }

        BookId = bookId;
        CustomerId = customerId;
        Kind = kind;
        MoneyAccountId = moneyAccountId;
        BranchId = branchId;
        CreditAccountId = creditAccountId;
        ReceiptDate = receiptDate;
        Reference = reference.Trim();
        Amount = amount;
        RefundOfId = refundOfId;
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
    public CustomerReceiptKind Kind
    {
        get; private set;
    }

    /// <summary>The bank, cash or M-Pesa ledger account the money enters, or leaves for a refund.</summary>
    public Guid MoneyAccountId
    {
        get; private set;
    }

    public Guid? BranchId
    {
        get; private set;
    }

    /// <summary>The customer's receivables account, or the customer deposits account for a deposit. Fixed when prepared.</summary>
    public Guid CreditAccountId
    {
        get; private set;
    }

    public DateOnly ReceiptDate
    {
        get; private set;
    }

    /// <summary>The bank transfer, cheque or M-Pesa transaction reference.</summary>
    public string Reference { get; private set; } = "";

    public decimal Amount
    {
        get; private set;
    }

    /// <summary>The receipt or deposit a refund gives back.</summary>
    public Guid? RefundOfId
    {
        get; private set;
    }

    public ReceivablesStatus Status { get; private set; } = ReceivablesStatus.Draft;
    public Guid? JournalId
    {
        get; private set;
    }
    public DateTimeOffset? PostedAt
    {
        get; private set;
    }
    public string? PostedBy
    {
        get; private set;
    }
    public DateTimeOffset? DiscardedAt
    {
        get; private set;
    }
    public string? DiscardedBy
    {
        get; private set;
    }

    public bool CanPost(string actor)
    {
        return Status == ReceivablesStatus.Draft && !string.IsNullOrWhiteSpace(actor) && !string.Equals(actor, CreatedBy, StringComparison.Ordinal);
    }

    public void MarkPosted(Guid journalId, string actor, DateTimeOffset now)
    {
        if (!CanPost(actor))
        {
            throw new InvalidOperationException("Only a draft prepared by someone else can be posted.");
        }

        Status = ReceivablesStatus.Posted;
        JournalId = journalId;
        PostedAt = now;
        PostedBy = actor;
        SetUpdatedInfo(actor, now);
    }

    public bool Discard(string actor, DateTimeOffset now)
    {
        if (Status != ReceivablesStatus.Draft)
        {
            return false;
        }

        Status = ReceivablesStatus.Discarded;
        DiscardedAt = now;
        DiscardedBy = actor;
        SetUpdatedInfo(actor, now);
        return true;
    }
}
