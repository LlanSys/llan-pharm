using System.Diagnostics.CodeAnalysis;

namespace LP.Domain.Features.Operations.StockFoundation.Entities;
public sealed class StockBatch : CatalogRecord
{
    private StockBatch()
    {
    }

    [SetsRequiredMembers]
    public StockBatch(Guid ownerId, Guid productId, string lot, DateOnly expiry, string actor)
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
    public DateOnly ExpiryDate { get; private set; }
    public bool IsBlocked { get; private set; }
    public string? RestrictionReason { get; private set; }

    public void Restrict(bool blocked, string reason, string actor, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        IsBlocked = blocked;
        RestrictionReason = reason.Trim();
        SetUpdatedInfo(actor, now);
    }

    public bool IsEligible(DateOnly businessDate)
    {
        return !IsBlocked && ExpiryDate > businessDate;
    }
}
