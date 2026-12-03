using LP.Domain.Shared.Entities;
using LP.Domain.Features.Operations.ProfessionalAccess.Enums;
using System.Diagnostics.CodeAnalysis;
namespace LP.Domain.Features.Operations.ProfessionalAccess.Entities;

public sealed class ProfessionalIdentity : BaseEntity
{
    private ProfessionalIdentity()
    {
    }
    [SetsRequiredMembers]
    public ProfessionalIdentity(Guid id, string actorId, ProfessionalKind kind, string registration, string recordedBy)
    {
        if (id == Guid.Empty || !Enum.IsDefined(kind))
        {
            throw new ArgumentException("Professional identity scope is required.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(actorId);
        ArgumentException.ThrowIfNullOrWhiteSpace(registration);
        ArgumentException.ThrowIfNullOrWhiteSpace(recordedBy);
        Id = id;
        ActorId = actorId;
        Kind = kind;
        Registration = registration.Trim().ToUpperInvariant();
        CreatedBy = recordedBy;
    }
    public string ActorId { get; private set; } = "";
    public ProfessionalKind Kind
    {
        get; private set;
    }
    public string Registration { get; private set; } = "";
    public DateTimeOffset? RetiredAt
    {
        get; private set;
    }
    public string? RetiredBy
    {
        get; private set;
    }
    public string? RetirementReason
    {
        get; private set;
    }
    public void Retire(string actor, string reason, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        if (actor == ActorId)
        {
            throw new InvalidOperationException("Independent review is required to retire a registration identity.");
        }

        if (RetiredAt.HasValue)
        {
            return;
        }

        RetiredAt = now;
        RetiredBy = actor;
        RetirementReason = reason.Trim();
    }

}
