using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Operations.ClinicalIntake.Entities;

public sealed class PrescriptionReleaseDecision : BaseEntity
{
    private PrescriptionReleaseDecision()
    {
    }

    [SetsRequiredMembers]
    public PrescriptionReleaseDecision(Guid id, Guid operationId, Guid intakeId, Guid lineId, Guid regimenRevisionId,
        int sequence, int quantity, byte[] protectedDecision, string actor, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(quantity);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sequence);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        Id = id;
        OperationId = operationId;
        IntakeId = intakeId;
        LineId = lineId;
        RegimenRevisionId = regimenRevisionId;
        Sequence = sequence;
        Quantity = quantity;
        ProtectedDecision = protectedDecision;
        CreatedBy = actor;
        CreatedAt = now;
    }

    public Guid OperationId { get; private set; }
    public Guid IntakeId { get; private set; }
    public Guid LineId { get; private set; }
    public Guid RegimenRevisionId { get; private set; }
    public int Sequence { get; private set; }
    public int Quantity { get; private set; }
    public byte[] ProtectedDecision { get; private set; } = [];
}
