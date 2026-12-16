using FluentValidation;

namespace LP.Application.Features.Accounting.Cash;

public sealed class UndoBankMatchValidator : AbstractValidator<UndoBankMatchCommand>
{
    public UndoBankMatchValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}
