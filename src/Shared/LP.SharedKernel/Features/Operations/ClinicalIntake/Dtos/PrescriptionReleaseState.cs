namespace LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

public sealed record PrescriptionReleaseState(Guid RegimenRevisionId, string Product, string Unit,
    bool IsCurrentRevision, int? PrescribedQuantity, long AuthorizedQuantity, long RemainingQuantity,
    int Sequence, bool HasPriorRevisionAuthorization, Guid? CurrentPolicyId, bool CanReviewSupplyRule, PrescriptionSupplyRuleResponse? Rule,
    PrescriptionReleaseSafety? Safety, IReadOnlyList<PrescriptionReleaseEvidence> CleanEvidence,
    IReadOnlyList<PrescriptionReleaseDecisionResponse> Decisions, bool HasMoreDecisions);
