using LP.Domain.Shared.Entities;
using System.Diagnostics.CodeAnalysis;
namespace LP.Domain.Features.Operations.ProfessionalAccess.Entities;

public sealed class BranchPracticePermit : BaseEntity
{
    private BranchPracticePermit()
    {
    }
    [SetsRequiredMembers]
    public BranchPracticePermit(Guid id, Guid branchId, int revision, string premises, string licence, string category, DateTimeOffset from, DateTimeOffset until, string evidence, string verifier, DateTimeOffset now)
    {
        if (id == Guid.Empty || branchId == Guid.Empty || revision < 1 || from >= until || until <= now)
        {
            throw new ArgumentException("Current premises validity is required.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(premises);
        ArgumentException.ThrowIfNullOrWhiteSpace(licence);
        ArgumentException.ThrowIfNullOrWhiteSpace(category);
        ArgumentException.ThrowIfNullOrWhiteSpace(evidence);
        ArgumentException.ThrowIfNullOrWhiteSpace(verifier);
        Id = id;
        BranchId = branchId;
        Revision = revision;
        Premises = premises.Trim().ToUpperInvariant();
        Licence = licence.Trim();
        Category = category.Trim();
        ValidFrom = from;
        ValidUntil = until;
        Evidence = evidence.Trim();
        VerifiedBy = verifier;
        VerifiedAt = now;
        CreatedBy = verifier;
    }
    public Guid BranchId
    {
        get; private set;
    }
    public int Revision
    {
        get; private set;
    }
    public string Premises { get; private set; } = "";
    public string Licence { get; private set; } = "";
    public string Category { get; private set; } = "";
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
