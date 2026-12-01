using LP.Domain.Shared.Entities;
using LP.Domain.Features.Operations.ProfessionalAccess.Enums;
using System.Diagnostics.CodeAnalysis;
namespace LP.Domain.Features.Operations.ProfessionalAccess.Entities;

public sealed class ProfessionalPolicy : BaseEntity
{
    private ProfessionalPolicy()
    {
    }
    [SetsRequiredMembers]
    public ProfessionalPolicy(Guid id, Guid branchId, int version, string responsibleActor, ProfessionalAction pharmacist, ProfessionalAction technologist, DateTimeOffset from, DateTimeOffset until, string rules, string source, string preparedBy, DateTimeOffset now)
    {
        if (id == Guid.Empty || branchId == Guid.Empty || version < 1 || from >= until || until <= now || ((int)pharmacist & ~15) != 0 || ((int)technologist & ~15) != 0)
        {
            throw new ArgumentException("A bounded policy scope is required.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(responsibleActor);
        ArgumentException.ThrowIfNullOrWhiteSpace(rules);
        ArgumentException.ThrowIfNullOrWhiteSpace(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(preparedBy);
        Id = id;
        BranchId = branchId;
        Version = version;
        ResponsibleActorId = responsibleActor;
        PharmacistActions = (int)pharmacist;
        TechnologistActions = (int)technologist;
        ValidFrom = from;
        ValidUntil = until;
        Rules = rules.Trim();
        Source = source.Trim();
        PreparedBy = preparedBy;
        PreparedAt = now;
        CreatedBy = preparedBy;
    }
    public Guid BranchId
    {
        get; private set;
    }
    public int Version
    {
        get; private set;
    }
    public string Jurisdiction { get; private set; } = "KE";
    public string ResponsibleActorId { get; private set; } = "";
    public int PharmacistActions
    {
        get; private set;
    }
    public int TechnologistActions
    {
        get; private set;
    }
    public DateTimeOffset ValidFrom
    {
        get; private set;
    }
    public DateTimeOffset ValidUntil
    {
        get; private set;
    }
    public string Rules { get; private set; } = "";
    public string Source { get; private set; } = "";
    public string PreparedBy { get; private set; } = "";
    public DateTimeOffset PreparedAt
    {
        get; private set;
    }
    public string? ApprovedBy
    {
        get; private set;
    }
    public DateTimeOffset? ApprovedAt
    {
        get; private set;
    }
    public Guid? ApprovalCredentialId
    {
        get; private set;
    }
    public Guid? ApprovalDutyId
    {
        get; private set;
    }
    public Guid? ApprovalPermitId
    {
        get; private set;
    }
    public string? ReviewEvidence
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
        return ApprovedAt.HasValue && !RevokedAt.HasValue && ValidFrom <= now && now < ValidUntil;
    }

    public bool Allows(ProfessionalKind kind, ProfessionalAction action)
    {
        return action is ProfessionalAction.ReviewPrescription or ProfessionalAction.AuthorizeSubstitution or ProfessionalAction.ReleaseSupply or ProfessionalAction.RestrictedSupply
            && ((kind == ProfessionalKind.Pharmacist ? PharmacistActions : kind == ProfessionalKind.PharmaceuticalTechnologist ? TechnologistActions : 0) & (int)action) == (int)action;
    }

    public void Approve(string actor, Guid credential, Guid duty, Guid permit, string evidence, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(evidence);

        if (actor != ResponsibleActorId || actor == PreparedBy || ApprovedAt.HasValue || RevokedAt.HasValue || ValidUntil <= now || credential == Guid.Empty || duty == Guid.Empty || permit == Guid.Empty)
        {
            throw new InvalidOperationException("An independent current professional review is required.");
        }

        ApprovedBy = actor;
        ApprovedAt = now;
        ApprovalCredentialId = credential;
        ApprovalDutyId = duty;
        ApprovalPermitId = permit;
        ReviewEvidence = evidence.Trim();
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
