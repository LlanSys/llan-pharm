using System.Diagnostics.CodeAnalysis;
using LP.Domain.Features.Accounting.Tax.Enums;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Tax.Entities;

/// <summary>
/// A reviewed correction of a VAT control account, such as input VAT apportioned to exempt supplies. Manual journals cannot
/// touch the VAT control accounts, so the tax owner records these here; one person prepares and another posts.
/// </summary>
public sealed class VatAdjustment : BaseEntity
{
    private VatAdjustment()
    {
    }

    [SetsRequiredMembers]
    public VatAdjustment(Guid bookId, TaxDirection side, bool increase, decimal amount, Guid counterAccountId, Guid? branchId,
        DateOnly transactionDate, string reason, string actor)
    {
        ArgumentNullException.ThrowIfNull(reason);
        ArgumentNullException.ThrowIfNull(actor);
        BookId = bookId;
        Side = side;
        Increase = increase;
        Amount = amount;
        CounterAccountId = counterAccountId;
        BranchId = branchId;
        TransactionDate = transactionDate;
        Reason = reason.Trim();
        CreatedBy = actor;
    }

    public Guid BookId { get; private set; }

    /// <summary>Which VAT control account changes: output or input.</summary>
    public TaxDirection Side { get; private set; }

    /// <summary>True raises the VAT balance; false lowers it.</summary>
    public bool Increase { get; private set; }

    public decimal Amount { get; private set; }

    /// <summary>The other side of the entry, for example the expense that absorbs input VAT that cannot be claimed.</summary>
    public Guid CounterAccountId { get; private set; }

    public Guid? BranchId { get; private set; }
    public DateOnly TransactionDate { get; private set; }
    public string Reason { get; private set; } = "";
    public VatDocumentStatus Status { get; private set; } = VatDocumentStatus.Draft;
    public Guid? JournalId { get; private set; }
    public DateTimeOffset? PostedAt { get; private set; }
    public string? PostedBy { get; private set; }
    public DateTimeOffset? DiscardedAt { get; private set; }
    public string? DiscardedBy { get; private set; }

    /// <summary>The change to the VAT balance in its own direction: positive raises it.</summary>
    public decimal SignedAmount => Increase ? Amount : -Amount;

    /// <summary>The VAT control line: output balances are credits, input balances are debits.</summary>
    public (decimal Debit, decimal Credit) VatLine => (Side == TaxDirection.Output) == Increase ? (0m, Amount) : (Amount, 0m);

    public (decimal Debit, decimal Credit) CounterLine => (VatLine.Credit, VatLine.Debit);

    public bool CanPost(string actor)
    {
        return Status == VatDocumentStatus.Draft && !string.IsNullOrWhiteSpace(actor) && actor != CreatedBy;
    }

    public void MarkPosted(Guid journalId, string actor, DateTimeOffset now)
    {
        if (!CanPost(actor))
        {
            throw new InvalidOperationException("Only a draft prepared by someone else can be posted.");
        }

        Status = VatDocumentStatus.Posted;
        JournalId = journalId;
        PostedAt = now;
        PostedBy = actor;
        SetUpdatedInfo(actor, now);
    }

    public bool Discard(string actor, DateTimeOffset now)
    {
        if (Status != VatDocumentStatus.Draft)
        {
            return false;
        }

        Status = VatDocumentStatus.Discarded;
        DiscardedAt = now;
        DiscardedBy = actor;
        SetUpdatedInfo(actor, now);
        return true;
    }
}
