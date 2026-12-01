using System.Diagnostics.CodeAnalysis;

namespace LP.Domain.Features.Operations.StockFoundation.Entities;
public sealed class StockBatch : CatalogRecord
{
    private StockBatch()
    {
    }

    [SetsRequiredMembers]
    public StockBatch(Guid ownerId, Guid productId, string lot, DateOnly? expiry, string actor)
    {
        ArgumentNullException.ThrowIfNull(lot);
        ArgumentNullException.ThrowIfNull(actor);
        LegalOwnerId = ownerId;
        ProductId = productId;
        Lot = lot.Trim().ToUpperInvariant();
        ExpiryDate = expiry;
        CreatedBy = actor;
    }

    public Guid LegalOwnerId { get; private set; }
    public Guid ProductId { get; private set; }
    public string Lot { get; private set; } = "";
    public DateOnly? ExpiryDate { get; private set; }
    public bool IsBlocked { get; private set; }
    public string? RestrictionReason { get; private set; }
    public DateTimeOffset? RecalledAt { get; private set; }
    public string? RecallReference { get; private set; }

    public bool TryRecall(string reference, string reason, string actor, DateTimeOffset effectiveAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);

        if (RecalledAt.HasValue)
        {
            return false;
        }

        Restrict(true, reason, actor, effectiveAt);
        RecallReference = reference.Trim();
        RecalledAt = effectiveAt;
        return true;
    }

    public void Restrict(bool blocked, string reason, string actor, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);

        if (RecalledAt.HasValue)
        {
            throw new InvalidOperationException("A recalled batch retains its recall restriction.");
        }

        IsBlocked = blocked;
        RestrictionReason = reason.Trim();
        SetUpdatedInfo(actor, now);
    }

    public bool IsEligible(DateOnly businessDate)
    {
        return !IsBlocked && (!ExpiryDate.HasValue || ExpiryDate > businessDate);
    }
}
