using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed class VerifyFormulationValidator : AbstractValidator<VerifyFormulationCommand>
{
    public VerifyFormulationValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.Evidence).NotEmpty().MaximumLength(240);
        });
    }
}
