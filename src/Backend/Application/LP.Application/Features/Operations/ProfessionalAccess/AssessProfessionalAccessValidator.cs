using FluentValidation;
using LP.Domain.Features.Operations.ProfessionalAccess.Enums;
namespace LP.Application.Features.Operations.ProfessionalAccess;

public sealed class AssessProfessionalAccessValidator : AbstractValidator<AssessProfessionalAccessQuery>
{
    public AssessProfessionalAccessValidator()
    {
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.Action).Must(x => x is ProfessionalAction.ReviewPrescription or ProfessionalAction.AuthorizeSubstitution or ProfessionalAction.ReleaseSupply or ProfessionalAction.RestrictedSupply);
    }
}
