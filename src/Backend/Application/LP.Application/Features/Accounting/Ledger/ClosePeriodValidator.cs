using FluentValidation;
using LP.Domain.Features.Accounting.Ledger.Entities;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class ClosePeriodValidator : AbstractValidator<ClosePeriodCommand>
{
    public ClosePeriodValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        When(command => command.OverrideReason is not null,
            () => RuleFor(command => command.OverrideReason).NotEmpty().MaximumLength(PeriodEvent.ReasonLength));
    }
}
