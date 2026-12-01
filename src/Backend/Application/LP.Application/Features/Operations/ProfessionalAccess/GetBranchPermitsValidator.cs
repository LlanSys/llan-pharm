using FluentValidation;
namespace LP.Application.Features.Operations.ProfessionalAccess;

public sealed class GetBranchPermitsValidator : AbstractValidator<GetBranchPermitsQuery>
{
    public GetBranchPermitsValidator()
    {
        RuleFor(x => x.Page).InclusiveBetween(0, 100000);
    }
}
