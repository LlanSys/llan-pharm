namespace LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

public sealed record ReviewPrescriptionRegimenRequest(Guid OperationId, Guid RevisionId, int Quantity, string EvidenceReference);
