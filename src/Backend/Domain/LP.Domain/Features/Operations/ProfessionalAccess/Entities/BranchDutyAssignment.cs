using LP.Domain.Shared.Entities;
using LP.Domain.Features.Operations.Branches.Entities;
using LP.Domain.Features.Operations.ProfessionalAccess.Enums;
using System.Diagnostics.CodeAnalysis;
namespace LP.Domain.Features.Operations.ProfessionalAccess.Entities;

public sealed class BranchDutyAssignment : BaseEntity
{
    private BranchDutyAssignment()
    {
    }
    [SetsRequiredMembers]
    public BranchDutyAssignment(Guid id, Guid branchId, string actorId, BranchDuty duty, DateTimeOffset until, string reason, string grantedBy, DateTimeOffset now)
    {
        if (id == Guid.Empty || branchId == Guid.Empty || !Enum.IsDefined(duty) || until <= now)
        {
            throw new ArgumentException("Current branch duty scope is required.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(actorId);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        ArgumentException.ThrowIfNullOrWhiteSpace(grantedBy);
        Id = id;
        BranchId = branchId;
        ActorId = actorId;
        Duty = duty;
        ValidUntil = until;
        Reason = reason.Trim();
        GrantedBy = grantedBy;
        GrantedAt = now;
        CreatedBy = grantedBy;
    }
    public Guid BranchId
    {
        get; private set;
    }
    public PharmacyBranch Branch { get; private set; } = null!;
    public string ActorId { get; private set; } = "";
    public BranchDuty Duty
    {
        get; private set;
    }
    public DateTimeOffset ValidUntil
    {
        get; private set;
    }
    public string Reason { get; private set; } = "";
    public string GrantedBy { get; private set; } = "";
    public DateTimeOffset GrantedAt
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
        return !RevokedAt.HasValue && GrantedAt <= now && now < ValidUntil;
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
