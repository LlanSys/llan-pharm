using FluentValidation;
using LP.Application.Features.Accounting.Ledger;

namespace LP.Application.Features.Accounting.Tax;

public sealed class CreateTaxCodeValidator : AbstractValidator<CreateTaxCodeCommand>
{
    public CreateTaxCodeValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.BookId).NotEmpty();
            RuleFor(command => command.Request.Code).NotEmpty().MaximumLength(20).Matches("^[A-Za-z0-9][A-Za-z0-9_-]*$")
                .WithMessage("Use letters, digits, dashes or underscores for the code.");
            RuleFor(command => command.Request.Name).NotEmpty().MaximumLength(160);
            RuleFor(command => command.Request.Treatment).Must(TaxRules.IsTreatment).WithMessage("Choose a supported treatment.");
            RuleFor(command => command.Request.KraTaxType).Must(TaxRules.IsKraTaxType).WithMessage("The KRA tax type is one to four letters or digits.");
            RuleFor(command => command.Request.EffectiveFrom).Must(LedgerValidation.IsLedgerDate);
            RuleFor(command => command.Request.RatePercent).Must(TaxRules.IsRate).WithMessage("Enter a rate from 0 to 100 with at most four decimals.");
            RuleFor(command => command.Request.Rounding).Must(TaxRules.IsRounding).WithMessage("Choose a supported rounding.");
        });
    }
}
