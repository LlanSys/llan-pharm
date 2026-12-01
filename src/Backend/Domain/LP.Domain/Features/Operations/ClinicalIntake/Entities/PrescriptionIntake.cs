using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Operations.ClinicalIntake.Entities;

public sealed class PrescriptionIntake : BaseEntity
{
    private PrescriptionIntake()
    {
    }

    [SetsRequiredMembers]
    public PrescriptionIntake(Guid operationId, Guid branchId, Guid patientId, string source, string prescriber,
        string prescriberReference, DateOnly issuedOn, DateOnly? validThrough, string actorId, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(prescriber);
        ArgumentException.ThrowIfNullOrWhiteSpace(prescriberReference);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorId);

        if (source is not ("Paper" or "Electronic") || validThrough < issuedOn)
        {
            throw new ArgumentException("Source and dates must be consistent.");
        }

        OperationId = operationId;
        BranchId = branchId;
        PatientId = patientId;
        Source = source;
        Prescriber = prescriber.Trim();
        PrescriberReference = prescriberReference.Trim();
        IssuedOn = issuedOn;
        ValidThrough = validThrough;
        CreatedBy = actorId;
        CreatedAt = now;
    }

    public Guid OperationId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid PatientId { get; private set; }
    public PatientRecord Patient { get; private set; } = null!;
    public string Source { get; private set; } = "";
    public string Prescriber { get; private set; } = "";
    public string PrescriberReference { get; private set; } = "";
    public DateOnly IssuedOn { get; private set; }
    public DateOnly? ValidThrough { get; private set; }

    public bool Matches(Guid patientId, string source, string prescriber, string prescriberReference,
        DateOnly issuedOn, DateOnly? validThrough, string actorId)
    {
        return PatientId == patientId && Source == source && Prescriber == prescriber.Trim()
            && PrescriberReference == prescriberReference.Trim() && IssuedOn == issuedOn
            && ValidThrough == validThrough && CreatedBy == actorId;
    }
}
