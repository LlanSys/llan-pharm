using FluentValidation;
namespace LP.Application.Features.Operations.ProfessionalAccess;

public sealed class GetProfessionalAuditValidator : AbstractValidator<GetProfessionalAuditQuery>
{
    public GetProfessionalAuditValidator()
    {
        RuleFor(x => x.Page).InclusiveBetween(0, 100000);
    }
}
