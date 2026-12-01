namespace LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

public sealed record PrescriptionQuantityExplanation(int? SuggestedQuantity, string Unit, IReadOnlyList<string> Reasons,
    bool CanReview, string? LabelPreview);
