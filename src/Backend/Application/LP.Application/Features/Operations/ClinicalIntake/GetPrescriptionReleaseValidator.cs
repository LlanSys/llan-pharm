using FluentValidation;

namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed class GetPrescriptionReleaseValidator : AbstractValidator<GetPrescriptionReleaseQuery>
{
    public GetPrescriptionReleaseValidator()
    {
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.IntakeId).NotEmpty();
        RuleFor(x => x.RegimenRevisionId).NotEmpty();
        RuleFor(x => x.Page).InclusiveBetween(0, 10_000);
    }
}
