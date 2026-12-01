namespace LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

public sealed record PrescriptionSafetyRevisionResponse(Guid Id, int Revision, string ActorId, DateTimeOffset RecordedAt,
    RecordPrescriptionSafetyRequest Details, string InteractionStatus, DiagnosisCatalogEntry? Diagnosis);
