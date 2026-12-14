using FluentValidation;

namespace LP.Application.Features.Accounting.Tax;

public sealed class ConfirmKraMappingValidator : AbstractValidator<ConfirmKraMappingCommand>
{
    public ConfirmKraMappingValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}
