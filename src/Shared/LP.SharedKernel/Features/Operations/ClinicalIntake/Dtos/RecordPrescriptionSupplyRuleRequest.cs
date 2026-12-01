namespace LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

public sealed record RecordPrescriptionSupplyRuleRequest(Guid OperationId, Guid PolicyId, Guid? ExpectedRuleId,
    string Classification, bool AllowPartial, string EvidenceReference);
