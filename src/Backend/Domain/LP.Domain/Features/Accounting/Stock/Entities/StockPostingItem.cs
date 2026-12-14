using System.Diagnostics.CodeAnalysis;
using LP.Domain.Features.Accounting.Stock.Enums;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Stock.Entities;

/// <summary>
/// One committed stock occurrence from Operations on its way into the ledger. The source fact is copied at intake, so a
/// retry never needs Operations again. Unique per source kind and key; retained, never deleted.
/// </summary>
public sealed class StockPostingItem : BaseEntity
{
    public const int ReasonLength = 300;
    private readonly List<StockPostingLine> _lines = [];

    private StockPostingItem()
    {
    }

    [SetsRequiredMembers]
    public StockPostingItem(Guid legalOwnerId, string sourceKind, string sourceKey, string reference, string? reasonCode,
        Guid? transferId, Guid? fromBranchId, Guid? toBranchId, DateOnly transactionDate, DateTimeOffset recordedAt, string actor)
    {
        ArgumentNullException.ThrowIfNull(sourceKind);
        ArgumentNullException.ThrowIfNull(sourceKey);
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(actor);
        LegalOwnerId = legalOwnerId;
        SourceKind = sourceKind;
        SourceKey = sourceKey;
        Reference = reference.Trim();
        ReasonCode = reasonCode;
        TransferId = transferId;
        FromBranchId = fromBranchId;
        ToBranchId = toBranchId;
        TransactionDate = transactionDate;
        RecordedAt = recordedAt;
        CreatedBy = actor;
    }

    public Guid LegalOwnerId { get; private set; }
    public string SourceKind { get; private set; } = "";
    public string SourceKey { get; private set; } = "";
    public string Reference { get; private set; } = "";
    public string? ReasonCode { get; private set; }
    public Guid? TransferId { get; private set; }
    public Guid? FromBranchId { get; private set; }
    public Guid? ToBranchId { get; private set; }

    /// <summary>The occurrence date in its branch's time zone; a late posting keeps it.</summary>
    public DateOnly TransactionDate { get; private set; }

    /// <summary>When Operations recorded the occurrence: the queue's processing order.</summary>
    public DateTimeOffset RecordedAt { get; private set; }

    public StockPostingStatus Status { get; private set; } = StockPostingStatus.Pending;

    /// <summary>Why the item failed, waits or was ignored. Written by the ledger, never copied from source text.</summary>
    public string? StatusReason { get; private set; }

    public int Attempts { get; private set; }
    public DateTimeOffset? LastAttemptAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public Guid? JournalId { get; private set; }

    /// <summary>The value the occurrence moved, once valued.</summary>
    public decimal? Value { get; private set; }

    /// <summary>True once the occurrence changed the valuation subledger (posted, or ignored with a cost).</summary>
    public bool ValuationApplied { get; private set; }

    public IReadOnlyCollection<StockPostingLine> Lines => _lines;

    public bool IsOpen => Status is StockPostingStatus.Pending or StockPostingStatus.Failed;

    public StockPostingLine AddLine(Guid branchId, Guid productId, string product, string baseUnit, long delta, decimal? unitCost,
        string? reasonCode)
    {
        var line = new StockPostingLine(Id, _lines.Count + 1, branchId, productId, product, baseUnit, delta, unitCost, reasonCode, CreatedBy)
        {
            TenantId = TenantId
        };
        _lines.Add(line);
        return line;
    }

    public void MarkPosted(Guid? journalId, decimal value, string actor, DateTimeOffset now)
    {
        Complete(StockPostingStatus.Posted, null, value, actor, now);
        JournalId = journalId;
    }

    public void MarkIgnored(string reason, decimal value, string actor, DateTimeOffset now)
    {
        Complete(StockPostingStatus.Ignored, reason, value, actor, now);
    }

    public void MarkFailed(string reason, string actor, DateTimeOffset now)
    {
        EnsureOpen();
        Status = StockPostingStatus.Failed;
        StatusReason = Clip(reason);
        Attempt(actor, now);
    }

    /// <summary>Keeps the item pending behind an earlier open item for one of its products, so averages stay in order.</summary>
    public void Wait(string reason, string actor, DateTimeOffset now)
    {
        EnsureOpen();
        Status = StockPostingStatus.Pending;
        StatusReason = Clip(reason);
        SetUpdatedInfo(actor, now);
    }

    /// <summary>Records the unit cost a person supplied for a product the ledger had no cost for. Audited on the line.</summary>
    public bool SupplyUnitCost(Guid productId, decimal unitCost, string actor, DateTimeOffset now)
    {
        if (!IsOpen || unitCost < 0)
        {
            return false;
        }

        var lines = _lines.Where(line => line.ProductId == productId && line.Delta > 0 && !line.UnitCost.HasValue).ToArray();

        foreach (var line in lines)
        {
            line.Supply(unitCost, actor, now);
        }

        if (lines.Length > 0)
        {
            SetUpdatedInfo(actor, now);
        }

        return lines.Length > 0;
    }

    private void Complete(StockPostingStatus status, string? reason, decimal value, string actor, DateTimeOffset now)
    {
        EnsureOpen();
        Status = status;
        StatusReason = reason is null ? null : Clip(reason);
        Value = value;
        ValuationApplied = true;
        CompletedAt = now;
        Attempt(actor, now);
    }

    private void Attempt(string actor, DateTimeOffset now)
    {
        Attempts++;
        LastAttemptAt = now;
        SetUpdatedInfo(actor, now);
    }

    private void EnsureOpen()
    {
        if (!IsOpen)
        {
            throw new InvalidOperationException("A posted or ignored stock occurrence is final.");
        }
    }

    private static string Clip(string reason)
    {
        var text = reason.Trim();
        return text.Length <= ReasonLength ? text : text[..ReasonLength];
    }
}
