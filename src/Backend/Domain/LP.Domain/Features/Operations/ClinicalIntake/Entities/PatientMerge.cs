using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Operations.ClinicalIntake.Entities;

public sealed class PatientMerge : BaseEntity
{
    private PatientMerge()
    {
    }

    [SetsRequiredMembers]
    public PatientMerge(Guid operationId, Guid sourceId, Guid targetId, string reason, string actorId, DateTimeOffset now)
    {
        if (sourceId == targetId)
        {
            throw new ArgumentException("The records must be different.", nameof(targetId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorId);
        OperationId = operationId;
        SourceId = sourceId;
        TargetId = targetId;
        Reason = reason.Trim();
        CreatedBy = actorId;
        CreatedAt = now;
    }

    public Guid OperationId { get; private set; }
    public Guid SourceId { get; private set; }
    public Guid TargetId { get; private set; }
    public string Reason { get; private set; } = "";

    public bool Matches(Guid sourceId, Guid targetId, string reason, string actorId)
    {
        return SourceId == sourceId && TargetId == targetId && Reason == reason.Trim() && CreatedBy == actorId;
    }
}
