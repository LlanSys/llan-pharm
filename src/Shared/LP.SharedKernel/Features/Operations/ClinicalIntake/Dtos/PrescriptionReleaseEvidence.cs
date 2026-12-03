namespace LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

public sealed record PrescriptionReleaseEvidence(Guid Id, string ContentType, DateTimeOffset UploadedAt);
