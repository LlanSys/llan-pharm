using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Operations.ClinicalIntake.Entities;

public sealed class PrescriptionRegimenRevision : BaseEntity
{
    private PrescriptionRegimenRevision()
    {
    }

    [SetsRequiredMembers]
    public PrescriptionRegimenRevision(Guid id, Guid operationId, Guid intakeId, Guid lineId, int revision,
        byte[] protectedDocument, string actor, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(revision);
        Id = id;
        OperationId = operationId;
        IntakeId = intakeId;
        LineId = lineId;
        Revision = revision;
        ProtectedDocument = protectedDocument;
        CreatedBy = actor;
        CreatedAt = now;
    }

    public Guid OperationId { get; private set; }
    public Guid IntakeId { get; private set; }
    public Guid LineId { get; private set; }
    public int Revision { get; private set; }
    public byte[] ProtectedDocument { get; private set; } = [];
    public Guid? ReviewOperationId { get; private set; }
    public byte[]? ProtectedReview { get; private set; }
    public DateTimeOffset? ReviewedAt { get; private set; }
    public string? ReviewedBy { get; private set; }

    public bool TryReview(Guid operationId, byte[] review, string actor, DateTimeOffset now)
    {
        if (ReviewOperationId.HasValue || operationId == Guid.Empty
            || string.Equals(CreatedBy, actor, StringComparison.Ordinal))
        {
            return false;
        }

        ReviewOperationId = operationId;
        ProtectedReview = review;
        ReviewedBy = actor;
        ReviewedAt = now;
        SetUpdatedInfo(actor, now);
        return true;
    }
}
