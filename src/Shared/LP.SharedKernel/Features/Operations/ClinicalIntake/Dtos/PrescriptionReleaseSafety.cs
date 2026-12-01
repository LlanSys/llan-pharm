namespace LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

public sealed record PrescriptionReleaseSafety(Guid Id, string AllergyStatus, IReadOnlyList<ReportedAllergy> Allergies,
    string? AllergySource, InteractionSourceNote? Interaction, string? PatientConcern, bool CanUseForRelease);
