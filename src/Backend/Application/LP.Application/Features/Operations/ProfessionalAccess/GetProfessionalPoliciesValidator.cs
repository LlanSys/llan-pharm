using FluentValidation;
namespace LP.Application.Features.Operations.ProfessionalAccess;

public sealed class GetProfessionalPoliciesValidator : AbstractValidator<GetProfessionalPoliciesQuery>
{
    public GetProfessionalPoliciesValidator()
    {
        RuleFor(x => x.Page).InclusiveBetween(0, 100000);
    }
}
