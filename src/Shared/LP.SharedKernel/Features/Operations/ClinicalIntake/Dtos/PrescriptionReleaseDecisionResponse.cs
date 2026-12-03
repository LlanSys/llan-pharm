namespace LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

public sealed record PrescriptionReleaseDecisionResponse(Guid Id, Guid RegimenRevisionId, int Sequence,
    RecordPrescriptionReleaseDecisionRequest Details, string Unit, string ReviewerId, DateTimeOffset RecordedAt,
    Guid PolicyId, int PolicyVersion, Guid CredentialId, Guid DutyId, Guid PermitId);
