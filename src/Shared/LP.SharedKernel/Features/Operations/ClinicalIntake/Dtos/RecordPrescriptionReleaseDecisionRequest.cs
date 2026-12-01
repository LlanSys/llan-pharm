namespace LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

public sealed record RecordPrescriptionReleaseDecisionRequest(Guid OperationId, int ExpectedSequence,
    string Outcome, int Quantity, Guid? RuleId, Guid? SafetyRevisionId, Guid? EvidenceId,
    string Rationale, string? SafetyAssessment, string? SubstitutionConcern);
