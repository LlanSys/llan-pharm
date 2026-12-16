using System.Diagnostics.CodeAnalysis;
using LP.Domain.Features.Accounting.Receivables.Enums;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Receivables.Entities;

/// <summary>
/// One committed sale, return or provider settlement on its way into the ledger. What the source sent is kept whole at intake, so
/// nothing is lost when the ledger refuses it and a retry never needs the source again. Unique per kind and key; never deleted.
/// </summary>
public sealed class SourcePosting : BaseEntity
{
    public const int ReasonLength = 300;

    private SourcePosting()
    {
    }

    [SetsRequiredMembers]
    public SourcePosting(Guid legalOwnerId, string kind, string sourceKey, string? originalKey, string reference, DateOnly transactionDate,
        DateTimeOffset recordedAt, decimal total, string payload, string actor)
    {
        ArgumentNullException.ThrowIfNull(kind);
        ArgumentNullException.ThrowIfNull(sourceKey);
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(payload);
        ArgumentNullException.ThrowIfNull(actor);
        LegalOwnerId = legalOwnerId;
        Kind = kind;
        SourceKey = sourceKey.Trim();
        OriginalKey = string.IsNullOrWhiteSpace(originalKey) ? null : originalKey.Trim();
        Reference = reference.Trim();
        TransactionDate = transactionDate;
        RecordedAt = recordedAt;
        Total = total;
        Payload = payload;
        CreatedBy = actor;
    }

    public Guid LegalOwnerId
    {
        get; private set;
    }
    public string Kind { get; private set; } = "";
    public string SourceKey { get; private set; } = "";

    /// <summary>The sale a return corrects.</summary>
    public string? OriginalKey
    {
        get; private set;
    }

    public string Reference { get; private set; } = "";
    public DateOnly TransactionDate
    {
        get; private set;
    }

    /// <summary>When the source committed it: the order in which the queue is worked.</summary>
    public DateTimeOffset RecordedAt
    {
        get; private set;
    }

    /// <summary>The gross amount of the sale, return or settlement.</summary>
    public decimal Total
    {
        get; private set;
    }

    /// <summary>What the source sent, in one canonical form, so a replay can be compared exactly.</summary>
    public string Payload { get; private set; } = "";

    public SourcePostingStatus Status { get; private set; } = SourcePostingStatus.Pending;

    /// <summary>Why the ledger refused it. Written by the ledger, never copied from source text.</summary>
    public string? StatusReason
    {
        get; private set;
    }

    public int Attempts
    {
        get; private set;
    }
    public DateTimeOffset? LastAttemptAt
    {
        get; private set;
    }
    public DateTimeOffset? PostedAt
    {
        get; private set;
    }

    /// <summary>Empty when there was nothing to post, such as a sale worth zero.</summary>
    public Guid? JournalId
    {
        get; private set;
    }

    public bool IsOpen => Status != SourcePostingStatus.Posted;

    public void MarkPosted(Guid? journalId, string actor, DateTimeOffset now)
    {
        EnsureOpen();
        Status = SourcePostingStatus.Posted;
        StatusReason = null;
        JournalId = journalId;
        PostedAt = now;
        Attempt(actor, now);
    }

    public void MarkFailed(string reason, string actor, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(reason);
        EnsureOpen();
        var text = reason.Trim();
        Status = SourcePostingStatus.Failed;
        StatusReason = text.Length <= ReasonLength ? text : text[..ReasonLength];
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
            throw new InvalidOperationException("A posted source occurrence is final.");
        }
    }
}
