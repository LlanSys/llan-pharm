namespace LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

public sealed record PrescriptionEvidenceResponse(Guid Id, string ContentType, int Length, string Status,
    DateTimeOffset UploadedAt, DateTimeOffset? CheckedAt, DateTimeOffset? RetryAfter);
