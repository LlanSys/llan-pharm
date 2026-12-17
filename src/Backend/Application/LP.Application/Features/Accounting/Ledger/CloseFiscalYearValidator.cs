using FluentValidation;
using LP.Domain.Features.Accounting.Ledger.Entities;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class CloseFiscalYearValidator : AbstractValidator<CloseFiscalYearCommand>
{
    public CloseFiscalYearValidator()
    {
        RuleFor(command => command.BookId).NotEmpty();
        RuleFor(command => command.Year).InclusiveBetween(2000, 2100);
        When(command => command.OverrideReason is not null,
            () => RuleFor(command => command.OverrideReason).NotEmpty().MaximumLength(PeriodEvent.ReasonLength));
    }
}
