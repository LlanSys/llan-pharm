using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Operations.ClinicalIntake.Entities;

public sealed class PrescriptionSafetyRevision : BaseEntity
{
    private PrescriptionSafetyRevision()
    {
    }

    [SetsRequiredMembers]
    public PrescriptionSafetyRevision(Guid id, Guid operationId, Guid intakeId, int revision, byte[] protectedPayload,
        string actor, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(revision);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        Id = id;
        OperationId = operationId;
        IntakeId = intakeId;
        Revision = revision;
        ProtectedPayload = protectedPayload;
        CreatedBy = actor;
        CreatedAt = now;
    }

    public Guid OperationId { get; private set; }
    public Guid IntakeId { get; private set; }
    public int Revision { get; private set; }
    public byte[] ProtectedPayload { get; private set; } = [];
}
