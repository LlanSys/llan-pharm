using FluentValidation;
using LP.Application.Features.Accounting.Ledger;

namespace LP.Application.Features.Accounting.Tax;

public sealed class AddTaxRateValidator : AbstractValidator<AddTaxRateCommand>
{
    public AddTaxRateValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.EffectiveFrom).Must(LedgerValidation.IsLedgerDate);
            RuleFor(command => command.Request.RatePercent).Must(TaxRules.IsRate).WithMessage("Enter a rate from 0 to 100 with at most four decimals.");
            RuleFor(command => command.Request.Rounding).Must(TaxRules.IsRounding).WithMessage("Choose a supported rounding.");
        });
    }
}
