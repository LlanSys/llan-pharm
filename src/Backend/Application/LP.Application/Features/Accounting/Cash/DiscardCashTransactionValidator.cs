using FluentValidation;

namespace LP.Application.Features.Accounting.Cash;

public sealed class DiscardCashTransactionValidator : AbstractValidator<DiscardCashTransactionCommand>
{
    public DiscardCashTransactionValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}
