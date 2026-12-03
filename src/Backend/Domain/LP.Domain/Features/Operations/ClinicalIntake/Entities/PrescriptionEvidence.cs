using System.Diagnostics.CodeAnalysis;
using LP.Domain.Features.Operations.ClinicalIntake.Enums;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Operations.ClinicalIntake.Entities;

public sealed class PrescriptionEvidence : BaseEntity
{
    private PrescriptionEvidence()
    {
    }

    [SetsRequiredMembers]
    public PrescriptionEvidence(Guid id, Guid operationId, Guid intakeId, string contentType, int length,
        string checksum, byte[] protectedContent, string actor, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        Id = id;
        OperationId = operationId;
        IntakeId = intakeId;
        ContentType = contentType;
        Length = length;
        Checksum = checksum;
        ProtectedContent = protectedContent;
        CreatedBy = actor;
        CreatedAt = now;
    }

    public Guid OperationId { get; private set; }
    public Guid IntakeId { get; private set; }
    public string ContentType { get; private set; } = "";
    public int Length { get; private set; }
    public string Checksum { get; private set; } = "";
    public byte[] ProtectedContent { get; private set; } = [];
    public PrescriptionEvidenceStatus Status { get; private set; } = PrescriptionEvidenceStatus.Pending;
    public Guid? LeaseId { get; private set; }
    public DateTimeOffset? LeaseUntil { get; private set; }
    public DateTimeOffset? CheckedAt { get; private set; }
    public string? ScanEngine { get; private set; }
    public string? ScanDefinitions { get; private set; }
    public DateTimeOffset? RetryAfter { get; private set; }

    public bool TryBeginCheck(Guid leaseId, string actor, DateTimeOffset now)
    {
        if (Status is PrescriptionEvidenceStatus.Clean or PrescriptionEvidenceStatus.Blocked
            || LeaseUntil > now || RetryAfter > now)
        {
            return false;
        }

        Status = PrescriptionEvidenceStatus.Checking;
        LeaseId = leaseId;
        LeaseUntil = now.AddMinutes(2);
        RetryAfter = null;
        SetUpdatedInfo(actor, now);
        return true;
    }

    public bool TryFinishCheck(Guid leaseId, PrescriptionEvidenceStatus status, string? engine, string? definitions,
        string actor, DateTimeOffset now)
    {
        if (Status != PrescriptionEvidenceStatus.Checking || LeaseId != leaseId || LeaseUntil <= now)
        {
            return false;
        }

        if (status is not (PrescriptionEvidenceStatus.Clean or PrescriptionEvidenceStatus.Blocked
            or PrescriptionEvidenceStatus.RetryRequired))
        {
            throw new ArgumentOutOfRangeException(nameof(status));
        }

        Status = status;
        CheckedAt = now;
        ScanEngine = engine;
        ScanDefinitions = definitions;
        LeaseId = null;
        LeaseUntil = null;
        RetryAfter = status == PrescriptionEvidenceStatus.RetryRequired ? now.AddSeconds(30) : null;
        SetUpdatedInfo(actor, now);
        return true;
    }
}
