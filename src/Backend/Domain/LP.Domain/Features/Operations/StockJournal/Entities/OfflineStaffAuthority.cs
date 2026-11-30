using LP.Domain.Shared.Entities;
using System.Diagnostics.CodeAnalysis;
namespace LP.Domain.Features.Operations.StockJournal.Entities;

public sealed class OfflineStaffAuthority : BaseEntity
{
    private OfflineStaffAuthority()
    {
    }
    [SetsRequiredMembers]
    public OfflineStaffAuthority(Guid id, Guid assignmentId, Guid windowId, string actorId, string publicKey,
        string canonical, DateTimeOffset issuedAt, DateTimeOffset expiresAt, string keyId, string payload, string signature)
    {
        if (id == Guid.Empty || assignmentId == Guid.Empty || windowId == Guid.Empty)
        {
            throw new ArgumentException("Authority scope is required.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(actorId);
        ArgumentException.ThrowIfNullOrWhiteSpace(publicKey);

        if (expiresAt <= issuedAt || expiresAt - issuedAt > TimeSpan.FromHours(12))
        {
            throw new ArgumentOutOfRangeException(nameof(expiresAt));
        }

        Id = id;
        AssignmentId = assignmentId;
        WindowId = windowId;
        ActorId = actorId;
        PublicKey = publicKey;
        Canonical = canonical;
        IssuedAt = issuedAt;
        ExpiresAt = expiresAt;
        KeyId = keyId;
        Payload = payload;
        Signature = signature;
        CreatedBy = actorId;
    }
    public Guid AssignmentId
    {
        get; private set;
    }
    public Guid WindowId
    {
        get; private set;
    }
    public string ActorId { get; private set; } = "";
    public string PublicKey { get; private set; } = "";
    public string Canonical { get; private set; } = "";
    public DateTimeOffset IssuedAt
    {
        get; private set;
    }
    public DateTimeOffset ExpiresAt
    {
        get; private set;
    }
    public string KeyId { get; private set; } = "";
    public string Payload { get; private set; } = "";
    public string Signature { get; private set; } = "";
}
