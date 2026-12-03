using FluentValidation;
namespace LP.Application.Features.Operations.ProfessionalAccess;

public sealed class GetBranchDutiesValidator : AbstractValidator<GetBranchDutiesQuery>
{
    public GetBranchDutiesValidator()
    {
        RuleFor(x => x.Page).InclusiveBetween(0, 100000);
    }
}
