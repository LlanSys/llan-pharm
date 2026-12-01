namespace LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

public sealed record RecordPrescriptionSafetyRequest(Guid OperationId, int ExpectedRevision, string AllergyStatus,
    IReadOnlyList<ReportedAllergy> Allergies, string? AllergySource, InteractionSourceNote? Interaction,
    DiagnosisCodeSelection? Diagnosis, string? PatientConcern);
