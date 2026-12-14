using FluentValidation;
using LP.Application.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger;

namespace LP.Application.Features.Accounting.Tax;

public sealed class GetTaxQuoteValidator : AbstractValidator<GetTaxQuoteQuery>
{
    public GetTaxQuoteValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
        RuleFor(query => query).Must(query => query.ProductId.HasValue != query.TaxCodeId.HasValue)
            .WithMessage("Give either a product or a tax code.");
        RuleFor(query => query.Date).Must(LedgerValidation.IsLedgerDate);
        RuleFor(query => query.Amount).Must(LedgerAmounts.IsValid).WithMessage("Enter an amount with at most two decimals.");
        RuleFor(query => query.Direction).Must(TaxRules.IsDirection).WithMessage("Choose Output or Input.");
    }
}
