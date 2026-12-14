using FluentValidation;
using LP.Application.Features.Accounting.Ledger;

namespace LP.Application.Features.Accounting.Tax;

public sealed class SetProductTaxValidator : AbstractValidator<SetProductTaxCommand>
{
    public SetProductTaxValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.BookId).NotEmpty();
            RuleFor(command => command.Request.ProductId).NotEmpty();
            RuleFor(command => command.Request.TaxCodeId).NotEmpty();
            RuleFor(command => command.Request.EffectiveFrom).Must(LedgerValidation.IsLedgerDate);
            RuleFor(command => command.Request.ItemClassCode).Must(value => TaxRules.IsItemCode(value, 20)).WithMessage("The item classification code is at most 20 letters or digits.");
            RuleFor(command => command.Request.ItemTypeCode).Must(value => TaxRules.IsItemCode(value, 4)).WithMessage("The item type code is at most 4 letters or digits.");
            RuleFor(command => command.Request.PackagingUnitCode).Must(value => TaxRules.IsItemCode(value, 10)).WithMessage("The packaging unit code is at most 10 letters or digits.");
            RuleFor(command => command.Request.QuantityUnitCode).Must(value => TaxRules.IsItemCode(value, 10)).WithMessage("The quantity unit code is at most 10 letters or digits.");
            RuleFor(command => command.Request.OriginCountryCode).Must(value => value is null || value.Trim().Length is 0 or 2)
                .WithMessage("The origin country is a two-letter code.");
        });
    }
}
