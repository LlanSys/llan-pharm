using FluentValidation;

namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed class GetPrescriptionIntakesValidator : AbstractValidator<GetPrescriptionIntakesQuery>
{
    public GetPrescriptionIntakesValidator()
    {

        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.Page).InclusiveBetween(0, 100000);
    }
}
