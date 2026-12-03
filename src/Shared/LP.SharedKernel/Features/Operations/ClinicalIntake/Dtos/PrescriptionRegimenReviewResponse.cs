namespace LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

public sealed record PrescriptionRegimenReviewResponse(int ConfirmedQuantity, string EvidenceReference, string Label,
    string ReviewerId, DateTimeOffset ReviewedAt, Guid PolicyId, int PolicyVersion, Guid CredentialId, Guid DutyId, Guid PermitId);
