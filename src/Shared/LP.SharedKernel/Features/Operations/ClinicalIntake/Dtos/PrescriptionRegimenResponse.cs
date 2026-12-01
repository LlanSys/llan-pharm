namespace LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

public sealed record PrescriptionRegimenResponse(Guid Id, int Revision, bool IsLatest, string PreparedBy, DateTimeOffset RecordedAt,
    RecordPrescriptionRegimenRequest Details, PrescriptionRegimenProduct Product, PrescriptionQuantityExplanation Quantity,
    PrescriptionRegimenReviewResponse? Review);
