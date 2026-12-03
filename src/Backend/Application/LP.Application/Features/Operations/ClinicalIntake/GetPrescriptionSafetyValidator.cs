using FluentValidation;

namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed class GetPrescriptionSafetyValidator : AbstractValidator<GetPrescriptionSafetyQuery>
{
    public GetPrescriptionSafetyValidator()
    {
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.IntakeId).NotEmpty();
        RuleFor(x => x.Page).InclusiveBetween(0, 100000);
    }
}
