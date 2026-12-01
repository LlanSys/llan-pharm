namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed record PrescriptionEvidenceDownload(byte[] Content, string ContentType, string FileName);
