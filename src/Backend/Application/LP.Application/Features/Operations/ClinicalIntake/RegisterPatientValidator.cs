using FluentValidation;

namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed class RegisterPatientValidator : AbstractValidator<RegisterPatientCommand>
{
    public RegisterPatientValidator()
    {

        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Request.OperationId).NotEmpty();
            RuleFor(x => x.Request.Name).NotEmpty().MaximumLength(160);
        });
    }
}
