using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

namespace LP.Application.Features.Operations.ClinicalIntake;

internal sealed record PrescriptionSafetyDocument(RecordPrescriptionSafetyRequest Request, DiagnosisCatalogEntry? Diagnosis);
