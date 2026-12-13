using LP.Domain.Shared.Entities;
using System.Diagnostics.CodeAnalysis;

namespace LP.Domain.Features.Operations.StockFoundation.Entities;
public sealed class StockDocument : BaseEntity
{
    private StockDocument()
    {
    }

    [SetsRequiredMembers]
    public StockDocument(Guid id, Guid ownerId, Guid locationId, string kind, string reference, string reason, string canonical, string actor, string? reasonCode = null)
    {
        ArgumentNullException.ThrowIfNull(kind);
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(reason);
        ArgumentNullException.ThrowIfNull(canonical);
        ArgumentNullException.ThrowIfNull(actor);
        Id = id;
        LegalOwnerId = ownerId;
        LocationId = locationId;
        Kind = kind;
        Reference = reference.Trim().ToUpperInvariant();
        Reason = reason.Trim();
        ReasonCode = string.IsNullOrWhiteSpace(reasonCode) ? null : reasonCode.Trim();
        Canonical = canonical;
        CreatedBy = actor;
    }

    public DateTimeOffset? CancelledAt { get; private set; }
    public string? CancelledBy { get; private set; }
    public string? CancellationReason { get; private set; }

    public bool Cancel(string actor, string reason, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(actor) || string.IsNullOrWhiteSpace(reason))
        {
            return false;
        }

        if (PostedAt.HasValue)
        {
            return false;
        }

        if (CancelledAt.HasValue)
        {
            return CancellationReason == reason.Trim();
        }

        CancelledAt = now;
        CancelledBy = actor;
        CancellationReason = reason.Trim();
        return true;
    }

    public Guid LegalOwnerId { get; private set; }
    public Guid LocationId { get; private set; }
    public string Kind { get; private set; } = "";
    public string Reference { get; private set; } = "";
    public string Reason { get; private set; } = "";

    /// <summary>The adjustment reason code (expiry, damage, theft, found, correction). Null on other kinds and older rows.</summary>
    public string? ReasonCode { get; private set; }
    public string Canonical { get; private set; } = "";
    public DateTimeOffset? PostedAt { get; private set; }
    public string? PostedBy { get; private set; }
    public string? ApprovalEvidence { get; private set; }
    public ICollection<StockDocumentLine> Lines { get; private set; } = [];

    public bool CanPost(string actor, string evidence)
    {
        return !PostedAt.HasValue && !CancelledAt.HasValue && !string.IsNullOrWhiteSpace(actor) && actor != CreatedBy && !string.IsNullOrWhiteSpace(evidence) && Lines.Count > 0;
    }

    public void MarkPosted(string actor, string evidence, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(evidence);

        if (!CanPost(actor, evidence))
        {
            throw new InvalidOperationException("The document is not eligible for posting.");
        }

        PostedBy = actor;
        ApprovalEvidence = evidence.Trim();
        PostedAt = now;
    }
}
