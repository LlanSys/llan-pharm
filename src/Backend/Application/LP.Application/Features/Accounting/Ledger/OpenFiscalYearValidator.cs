using FluentValidation;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class OpenFiscalYearValidator : AbstractValidator<OpenFiscalYearCommand>
{
    public OpenFiscalYearValidator()
    {
        RuleFor(command => command.BookId).NotEmpty();
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () => RuleFor(command => command.Request.Year).InclusiveBetween(2000, 2100));
    }
}
