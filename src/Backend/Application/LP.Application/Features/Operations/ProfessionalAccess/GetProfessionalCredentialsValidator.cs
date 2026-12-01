using FluentValidation;
namespace LP.Application.Features.Operations.ProfessionalAccess;

public sealed class GetProfessionalCredentialsValidator : AbstractValidator<GetProfessionalCredentialsQuery>
{
    public GetProfessionalCredentialsValidator()
    {
        RuleFor(x => x.Page).InclusiveBetween(0, 100000);
    }
}
