using LP.Domain.Shared.Entities;
using System.Diagnostics.CodeAnalysis;
namespace LP.Domain.Features.Operations.ProfessionalAccess.Entities;

public sealed class ProfessionalCredential : BaseEntity
{
    private ProfessionalCredential()
    {
    }
    [SetsRequiredMembers]
    public ProfessionalCredential(Guid id, Guid identityId, int revision, string licence, DateTimeOffset from, DateTimeOffset until, string evidence, string verifier, DateTimeOffset now)
    {
        if (id == Guid.Empty || identityId == Guid.Empty || revision < 1 || from >= until || until <= now)
        {
            throw new ArgumentException("Current credential validity is required.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(licence);
        ArgumentException.ThrowIfNullOrWhiteSpace(evidence);
        ArgumentException.ThrowIfNullOrWhiteSpace(verifier);
        Id = id;
        IdentityId = identityId;
        Revision = revision;
        Licence = licence.Trim();
        ValidFrom = from;
        ValidUntil = until;
        Evidence = evidence.Trim();
        VerifiedBy = verifier;
        VerifiedAt = now;
        CreatedBy = verifier;
    }
    public Guid IdentityId
    {
        get; private set;
    }
    public ProfessionalIdentity Identity { get; private set; } = null!;
    public int Revision
    {
        get; private set;
    }
    public string Licence { get; private set; } = "";
    public DateTimeOffset ValidFrom
    {
        get; private set;
    }
    public DateTimeOffset ValidUntil
    {
        get; private set;
    }
    public string Evidence { get; private set; } = "";
    public string VerifiedBy { get; private set; } = "";
    public DateTimeOffset VerifiedAt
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
    public bool IsCurrentAt(DateTimeOffset now)
    {
        return !RevokedAt.HasValue && ValidFrom <= now && now < ValidUntil;
    }

    public void Revoke(string actor, string reason, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        if (RevokedAt.HasValue)
        {
            return;
        }

        RevokedAt = now;
        RevokedBy = actor;
        RevocationReason = reason.Trim();
    }
}
