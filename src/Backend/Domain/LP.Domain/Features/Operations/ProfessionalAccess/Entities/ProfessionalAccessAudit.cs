using LP.Domain.Shared.Entities;
using System.Diagnostics.CodeAnalysis;
namespace LP.Domain.Features.Operations.ProfessionalAccess.Entities;

public sealed class ProfessionalAccessAudit : BaseEntity
{
    private ProfessionalAccessAudit()
    {
    }
    [SetsRequiredMembers]
    public ProfessionalAccessAudit(Guid operation, Guid entity, Guid? branch, string kind, string requestHash, string actor, DateTimeOffset now)
    {
        if (operation == Guid.Empty || entity == Guid.Empty)
        {
            throw new ArgumentException("Audit identity is required.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(kind);
        ArgumentException.ThrowIfNullOrWhiteSpace(requestHash);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        Id = operation;
        EntityId = entity;
        BranchId = branch;
        Kind = kind;
        RequestHash = requestHash;
        ActorId = actor;
        OccurredAt = now;
        CreatedBy = actor;
    }
    public Guid EntityId
    {
        get; private set;
    }
    public Guid? BranchId
    {
        get; private set;
    }
    public string Kind { get; private set; } = "";
    public string RequestHash { get; private set; } = "";
    public string ActorId { get; private set; } = "";
    public DateTimeOffset OccurredAt
    {
        get; private set;
    }
}
