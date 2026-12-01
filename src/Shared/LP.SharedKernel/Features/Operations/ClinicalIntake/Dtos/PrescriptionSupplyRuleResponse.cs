namespace LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

public sealed record PrescriptionSupplyRuleResponse(Guid Id, Guid PolicyId, int Revision,
    string Classification, bool AllowPartial, string EvidenceReference, string ReviewerId, DateTimeOffset RecordedAt);
