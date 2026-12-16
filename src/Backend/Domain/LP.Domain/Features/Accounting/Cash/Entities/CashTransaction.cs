using System.Diagnostics.CodeAnalysis;
using LP.Domain.Features.Accounting.Cash.Enums;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Cash.Entities;

/// <summary>
/// Money into or out of a registered cash account that no other subledger records (bank charges, interest, drawings), or a
/// transfer between two of them. One person prepares it and another posts it. When it was prepared from a statement line, posting
/// matches the two.
/// </summary>
public sealed class CashTransaction : BaseEntity
{
    private CashTransaction()
    {
    }

    [SetsRequiredMembers]
    public CashTransaction(Guid bookId, CashTransactionKind kind, Guid cashAccountId, Guid? toCashAccountId, Guid? counterAccountId,
        Guid? counterBranchId, DateOnly transactionDate, string reference, string narration, decimal amount, Guid? statementLineId, string actor)
    {
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(narration);
        ArgumentNullException.ThrowIfNull(actor);
        var transfer = kind == CashTransactionKind.Transfer;

        if (transfer != toCashAccountId.HasValue || transfer == counterAccountId.HasValue || toCashAccountId == cashAccountId)
        {
            throw new ArgumentException("A transfer names another cash account; a receipt or payment names a ledger account.", nameof(kind));
        }

        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "A cash transaction is a positive amount.");
        }

        BookId = bookId;
        Kind = kind;
        CashAccountId = cashAccountId;
        ToCashAccountId = toCashAccountId;
        CounterAccountId = counterAccountId;
        CounterBranchId = transfer ? null : counterBranchId;
        TransactionDate = transactionDate;
        Reference = reference.Trim();
        Narration = narration.Trim();
        Amount = amount;
        StatementLineId = statementLineId;
        CreatedBy = actor;
    }

    public Guid BookId
    {
        get; private set;
    }
    public CashTransactionKind Kind
    {
        get; private set;
    }

    /// <summary>The account the money enters (receipt) or leaves (payment and transfer).</summary>
    public Guid CashAccountId
    {
        get; private set;
    }

    public Guid? ToCashAccountId
    {
        get; private set;
    }
    public Guid? CounterAccountId
    {
        get; private set;
    }
    public Guid? CounterBranchId
    {
        get; private set;
    }
    public DateOnly TransactionDate
    {
        get; private set;
    }
    public string Reference { get; private set; } = "";
    public string Narration { get; private set; } = "";
    public decimal Amount
    {
        get; private set;
    }

    /// <summary>The statement line this explains. A line has at most one transaction that is not discarded.</summary>
    public Guid? StatementLineId
    {
        get; private set;
    }

    public CashTransactionStatus Status { get; private set; } = CashTransactionStatus.Draft;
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

    /// <summary>What this does to one cash account: positive when money enters it, negative when it leaves, zero when not involved.</summary>
    public decimal EffectOn(Guid cashAccountId)
    {
        if (cashAccountId == ToCashAccountId)
        {
            return Amount;
        }

        return cashAccountId != CashAccountId ? 0m : Kind == CashTransactionKind.Receipt ? Amount : -Amount;
    }

    public bool CanPost(string actor)
    {
        return Status == CashTransactionStatus.Draft && !string.IsNullOrWhiteSpace(actor) && !string.Equals(actor, CreatedBy, StringComparison.Ordinal);
    }

    public void MarkPosted(Guid journalId, string actor, DateTimeOffset now)
    {
        if (!CanPost(actor))
        {
            throw new InvalidOperationException("Only a draft prepared by someone else can be posted.");
        }

        Status = CashTransactionStatus.Posted;
        JournalId = journalId;
        PostedAt = now;
        PostedBy = actor;
        SetUpdatedInfo(actor, now);
    }

    public bool Discard(string actor, DateTimeOffset now)
    {
        if (Status != CashTransactionStatus.Draft)
        {
            return false;
        }

        Status = CashTransactionStatus.Discarded;
        DiscardedAt = now;
        DiscardedBy = actor;
        SetUpdatedInfo(actor, now);
        return true;
    }
}
