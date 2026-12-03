using LP.Domain.Features.Operations.ClinicalIntake.Enums;

namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed record PrescriptionScanResult(PrescriptionEvidenceStatus Status, string? Engine, string? Definitions);
