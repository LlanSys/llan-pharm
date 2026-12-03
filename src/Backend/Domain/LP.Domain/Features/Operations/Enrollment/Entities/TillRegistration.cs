using LP.Domain.Shared.Entities;
namespace LP.Domain.Features.Operations.Enrollment.Entities;

public sealed class TillRegistration : BaseEntity
{
    public Guid BranchId { get; init; }
    public required string Name { get; init; }
    public required string TokenHash { get; init; }
    public DateTimeOffset ExpiresAt { get; init; }
    public Guid? InstallationId { get; private set; }
    public string? PublicKey { get; private set; }
    public DateTimeOffset? EnrolledAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }
    public string? RevokedBy { get; private set; }
    public string? RevocationReason { get; private set; }

    public bool TryEnroll(Guid installationId, string publicKey, DateTimeOffset now)
    {
        if (RevokedAt.HasValue || installationId == Guid.Empty || string.IsNullOrWhiteSpace(publicKey))
        {
            return false;
        }

        if (InstallationId.HasValue)
        {
            return InstallationId == installationId && string.Equals(PublicKey, publicKey, StringComparison.Ordinal);
        }

        if (now >= ExpiresAt)
        {
            return false;
        }
        InstallationId = installationId;
        PublicKey = publicKey;
        EnrolledAt = now;
        return true;
    }

    public bool Revoke(string actor, string reason, DateTimeOffset now)
    {
        if (RevokedAt.HasValue)
        {
            return false;
        }
        RevokedAt = now;
        RevokedBy = actor;
        RevocationReason = reason;
        SetUpdatedInfo(actor, now);
        return true;
    }
}
