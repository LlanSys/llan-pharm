using FluentValidation;

namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed class ReviewPrescriptionRegimenValidator : AbstractValidator<ReviewPrescriptionRegimenCommand>
{
    public ReviewPrescriptionRegimenValidator()
    {
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.IntakeId).NotEmpty();
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Request.OperationId).NotEmpty();
            RuleFor(x => x.Request.RevisionId).NotEmpty();
            RuleFor(x => x.Request.Quantity).InclusiveBetween(1, 1_000_000);
            RuleFor(x => x.Request.EvidenceReference).NotEmpty().MaximumLength(200);
        });
    }
}
