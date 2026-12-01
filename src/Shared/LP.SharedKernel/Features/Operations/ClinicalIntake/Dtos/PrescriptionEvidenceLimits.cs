namespace LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

public static class PrescriptionEvidenceLimits
{
    public const int MaxBytes = 2 * 1024 * 1024;
    public const int MaxFilesPerDraft = 8;
    public const int MaxRequestBytes = MaxBytes + 32 * 1024;
}
