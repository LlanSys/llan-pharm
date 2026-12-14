using System.Diagnostics.CodeAnalysis;
using LP.Domain.Features.Accounting.Ledger.Enums;
using LP.Domain.Features.Accounting.Tax;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Ledger.Entities;

/// <summary>
/// A double-entry journal. Drafts can be discarded; a posted journal is never edited and is corrected only by a linked
/// reversal.
/// </summary>
public sealed class Journal : BaseEntity
{
    private readonly List<JournalLine> _lines = [];

    private Journal()
    {
    }

    [SetsRequiredMembers]
    public Journal(Guid bookId, string sourceKind, string? sourceKey, DateOnly transactionDate, bool isAdjustment,
        string narration, string actor)
    {
        ArgumentNullException.ThrowIfNull(sourceKind);
        ArgumentNullException.ThrowIfNull(narration);
        ArgumentNullException.ThrowIfNull(actor);
        BookId = bookId;
        SourceKind = sourceKind.Trim();
        SourceKey = string.IsNullOrWhiteSpace(sourceKey) ? null : sourceKey.Trim();
        TransactionDate = transactionDate;
        IsAdjustment = isAdjustment;
        Narration = narration.Trim();
        CreatedBy = actor;
    }

    public Guid BookId { get; private set; }
    public long? Number { get; private set; }
    public string SourceKind { get; private set; } = "";

    /// <summary>Unique per book and source kind, so replaying a source never posts twice.</summary>
    public string? SourceKey { get; private set; }

    /// <summary>The real business date of the source. It is kept even when the journal posts in a later period.</summary>
    public DateOnly TransactionDate { get; private set; }

    /// <summary>The date the journal takes effect in the ledger.</summary>
    public DateOnly? PostingDate { get; private set; }

    public Guid? PeriodId { get; private set; }

    /// <summary>Requests period 13 of the transaction year for year-end and audit adjustments.</summary>
    public bool IsAdjustment { get; private set; }

    /// <summary>Posted after its transaction date's period had closed.</summary>
    public bool IsLate { get; private set; }

    public JournalStatus Status { get; private set; } = JournalStatus.Draft;
    public string Narration { get; private set; } = "";
    public DateTimeOffset? PostedAt { get; private set; }
    public string? PostedBy { get; private set; }
    public DateTimeOffset? DiscardedAt { get; private set; }
    public string? DiscardedBy { get; private set; }
    public Guid? ReversalOfId { get; private set; }
    public Guid? ReversedById { get; private set; }
    public IReadOnlyCollection<JournalLine> Lines => _lines;

    public decimal TotalDebit => _lines.Sum(line => line.Debit);
    public decimal TotalCredit => _lines.Sum(line => line.Credit);

    public void AddLine(Guid accountId, Guid? branchId, decimal debit, decimal credit, string? narration, TaxSnapshot? tax = null)
    {
        if (Status != JournalStatus.Draft)
        {
            throw new InvalidOperationException("Only a draft journal can change.");
        }

        _lines.Add(new JournalLine(Id, _lines.Count + 1, accountId, branchId, debit, credit, narration, CreatedBy, tax)
        {
            TenantId = TenantId
        });
    }

    /// <summary>Returns the first broken double-entry rule, or null when the journal balances.</summary>
    public string? BalanceError()
    {
        if (_lines.Count < 2)
        {
            return "A journal needs at least two lines.";
        }

        if (_lines.Any(line => !line.IsOneSided))
        {
            return "Each line needs either a debit or a credit, positive and with at most two decimal places.";
        }

        return TotalDebit == TotalCredit ? null : "Total debits must equal total credits.";
    }

    public void Post(long number, FiscalPeriod period, DateOnly postingDate, bool isLate, string actor, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(period);
        ArgumentNullException.ThrowIfNull(actor);

        if (Status != JournalStatus.Draft)
        {
            throw new InvalidOperationException("Only a draft journal can post.");
        }

        if (BalanceError() is { } error)
        {
            throw new InvalidOperationException(error);
        }

        if (!period.IsOpen || period.BookId != BookId)
        {
            throw new InvalidOperationException("A journal posts only into an open period of its own book.");
        }

        Number = number;
        PeriodId = period.Id;
        PostingDate = postingDate;
        IsLate = isLate;
        Status = JournalStatus.Posted;
        PostedAt = now;
        PostedBy = actor;
        SetUpdatedInfo(actor, now);
    }

    public bool Discard(string actor, DateTimeOffset now)
    {
        if (Status != JournalStatus.Draft)
        {
            return false;
        }

        Status = JournalStatus.Discarded;
        DiscardedAt = now;
        DiscardedBy = actor;
        SetUpdatedInfo(actor, now);
        return true;
    }

    /// <summary>Creates a draft that swaps every debit and credit of this posted journal.</summary>
    public Journal CreateReversal(DateOnly transactionDate, string narration, string actor)
    {
        if (Status != JournalStatus.Posted || ReversedById.HasValue || ReversalOfId.HasValue)
        {
            throw new InvalidOperationException("Only a posted journal that is not a reversal and not yet reversed can be reversed.");
        }

        var reversal = new Journal(BookId, JournalSources.Reversal, Id.ToString("D"), transactionDate, false, narration, actor)
        {
            TenantId = TenantId,
            ReversalOfId = Id
        };

        foreach (var line in _lines.OrderBy(line => line.LineNumber))
        {
            reversal.AddLine(line.AccountId, line.BranchId, line.Credit, line.Debit, line.Narration, line.Tax);
        }

        return reversal;
    }

    public void MarkReversed(Guid reversalId, string actor, DateTimeOffset now)
    {
        if (Status != JournalStatus.Posted || ReversedById.HasValue)
        {
            throw new InvalidOperationException("The journal cannot be marked reversed.");
        }

        ReversedById = reversalId;
        SetUpdatedInfo(actor, now);
    }
}
