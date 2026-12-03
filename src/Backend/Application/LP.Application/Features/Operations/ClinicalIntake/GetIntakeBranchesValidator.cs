using FluentValidation;

namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed class GetIntakeBranchesValidator : AbstractValidator<GetIntakeBranchesQuery>
{
    public GetIntakeBranchesValidator()
    {

        RuleFor(x => x.Page).InclusiveBetween(0, 100000);
    }
}
