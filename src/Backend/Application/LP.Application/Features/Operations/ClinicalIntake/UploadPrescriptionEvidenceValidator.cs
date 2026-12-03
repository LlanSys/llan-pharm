using FluentValidation;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed class UploadPrescriptionEvidenceValidator : AbstractValidator<UploadPrescriptionEvidenceCommand>
{
    public UploadPrescriptionEvidenceValidator()
    {
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.IntakeId).NotEmpty();
        RuleFor(x => x.OperationId).NotEmpty();
        RuleFor(x => x.Length).InclusiveBetween(1, PrescriptionEvidenceLimits.MaxBytes);
        RuleFor(x => x.Content).NotNull();
    }
}
