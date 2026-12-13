using FluentValidation;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class ClosePeriodValidator : AbstractValidator<ClosePeriodCommand>
{
    public ClosePeriodValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}
