using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

namespace LP.Application.Features.Operations.ClinicalIntake;

internal sealed record PrescriptionRegimenDocument(RecordPrescriptionRegimenRequest Request,
    PrescriptionRegimenProduct Product, PrescriptionQuantityExplanation Quantity);
