using FluentValidation;
namespace LP.Application.Features.Operations.ProfessionalAccess;

public sealed class ApproveProfessionalPolicyValidator : AbstractValidator<ApproveProfessionalPolicyCommand>
{
    public ApproveProfessionalPolicyValidator()
    {
        RuleFor(x => x.Request).NotNull();
        RuleFor(x => x.Id).NotEmpty();
        When(x => x.Request is not null, () => { RuleFor(x => x.Request.OperationId).NotEmpty(); RuleFor(x => x.Request.Evidence).NotEmpty().MaximumLength(1000); RuleFor(x => x.Request.CredentialId).NotEmpty(); });
    }
}
