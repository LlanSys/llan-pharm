using LP.Domain.Shared.Entities;
using System.Diagnostics.CodeAnalysis;
namespace LP.Domain.Features.Operations.StockAuthority.Entities;

public sealed class StockAllocation : BaseEntity
{
    private StockAllocation()
    {
    }
    [SetsRequiredMembers]
    public StockAllocation(Guid id, Guid windowId, Guid locationId, Guid batchId, long quantity,
        string reference, string canonical, string actor, string keyId, string payload, string signature,
        DateTimeOffset issuedAt, DateTimeOffset expiresAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);
        ArgumentException.ThrowIfNullOrWhiteSpace(canonical);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        ArgumentException.ThrowIfNullOrWhiteSpace(keyId);
        ArgumentException.ThrowIfNullOrWhiteSpace(payload);
        ArgumentException.ThrowIfNullOrWhiteSpace(signature);

        if (quantity is < 1 or > 1_000_000_000)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity));
        }

        if (expiresAt <= issuedAt || expiresAt - issuedAt > TimeSpan.FromHours(12))
        {
            throw new ArgumentOutOfRangeException(nameof(expiresAt));
        }
        Id = id;
        WindowId = windowId;
        LocationId = locationId;
        BatchId = batchId;
        Quantity = quantity;
        Reference = reference.Trim().ToUpperInvariant();
        Canonical = canonical;
        CreatedBy = actor;
        KeyId = keyId;
        Payload = payload;
        Signature = signature;
        IssuedAt = issuedAt;
        ExpiresAt = expiresAt;
    }
    public long ConsumedQuantity
    {
        get; private set;
    }
    public void Consume(long quantity)
    {
        if (quantity < 1 || quantity > Quantity - ConsumedQuantity)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity));
        }

        ConsumedQuantity += quantity;
    }
    public Guid WindowId
    {
        get; private set;
    }
    public StockAuthorityWindow Window { get; private set; } = null!;
    public Guid LocationId
    {
        get; private set;
    }
    public Guid BatchId
    {
        get; private set;
    }
    public long Quantity
    {
        get; private set;
    }
    public string Reference { get; private set; } = "";
    public string Canonical { get; private set; } = "";
    public string KeyId { get; private set; } = "";
    public string Payload { get; private set; } = "";
    public string Signature { get; private set; } = "";
    public DateTimeOffset IssuedAt
    {
        get; private set;
    }
    public DateTimeOffset ExpiresAt
    {
        get; private set;
    }
    public DateTimeOffset? RevokedAt
    {
        get; private set;
    }
    public string? RevokedBy
    {
        get; private set;
    }
    public string? RevocationReason
    {
        get; private set;
    }
    // Expiry and revocation stop future use, but cannot account for unknown offline consumption.
    public void Revoke(string actor, string reason, DateTimeOffset instant)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        if (RevokedAt.HasValue)
        {
            return;
        }
        RevokedAt = instant;
        RevokedBy = actor;
        RevocationReason = reason.Trim();
    }
}
