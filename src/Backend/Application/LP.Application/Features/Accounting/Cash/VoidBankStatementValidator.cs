using FluentValidation;

namespace LP.Application.Features.Accounting.Cash;

public sealed class VoidBankStatementValidator : AbstractValidator<VoidBankStatementCommand>
{
    public VoidBankStatementValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}
