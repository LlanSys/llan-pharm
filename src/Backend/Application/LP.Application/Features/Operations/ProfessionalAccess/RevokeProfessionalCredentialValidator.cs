using FluentValidation;
namespace LP.Application.Features.Operations.ProfessionalAccess;

public sealed class RevokeProfessionalCredentialValidator : AbstractValidator<RevokeProfessionalCredentialCommand>
{
    public RevokeProfessionalCredentialValidator()
    {
        RuleFor(x => x.Request).NotNull();
        RuleFor(x => x.Id).NotEmpty();
        When(x => x.Request is not null, () => { RuleFor(x => x.Request.OperationId).NotEmpty(); RuleFor(x => x.Request.Reason).NotEmpty().MaximumLength(1000); });
    }
}
