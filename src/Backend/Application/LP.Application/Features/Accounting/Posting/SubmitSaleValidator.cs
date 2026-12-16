using FluentValidation;
using LP.Application.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Tax.Entities;

namespace LP.Application.Features.Accounting.Posting;

public sealed class SubmitSaleValidator : AbstractValidator<SubmitSaleCommand>
{
    public SubmitSaleValidator()
    {
        RuleFor(command => command.Sale).NotNull();
        When(command => command.Sale is not null, () =>
        {
            RuleFor(command => command.Sale.LegalOwnerId).NotEmpty();
            RuleFor(command => command.Sale.BranchId).NotEmpty();
            RuleFor(command => command.Sale.SaleKey).NotEmpty().MaximumLength(200);
            RuleFor(command => command.Sale.Reference).NotEmpty().MaximumLength(60);
            RuleFor(command => command.Sale.TransactionDate).Must(LedgerValidation.IsLedgerDate);
            RuleFor(command => command.Sale.ReturnOfSaleKey).MaximumLength(200)
                .Must(key => key is null || !string.IsNullOrWhiteSpace(key)).WithMessage("A return names the sale it corrects.")
                .Must((command, key) => key is null || !string.Equals(key.Trim(), command.Sale.SaleKey?.Trim(), StringComparison.Ordinal))
                .WithMessage("A return has its own key.");

            RuleFor(command => command.Sale.Lines).NotNull().Must(lines => lines is { Count: > 0 and <= 400 })
                .WithMessage("A sale has between one and 400 lines.");

            RuleFor(command => command.Sale.Tenders).NotNull().Must(tenders => tenders is { Count: <= 50 });
            RuleFor(command => command.Sale.Charges).NotNull().Must(charges => charges is { Count: <= 10 })
                .Must(charges => charges is null || charges.Select(charge => charge.CustomerId).Distinct().Count() == charges.Count)
                .WithMessage("Charge each customer once per sale.");

            RuleForEach(command => command.Sale.Lines).ChildRules(line =>
            {
                line.RuleFor(item => item.Description).NotEmpty().MaximumLength(240);
                line.RuleFor(item => item.NetAmount).Must(LedgerAmounts.IsValid);
                line.RuleFor(item => item.TaxAmount).Must(LedgerAmounts.IsValid);
                line.RuleFor(item => item.TaxCodeId).NotEmpty();
                line.RuleFor(item => item.TaxRatePercent).Must(TaxRate.IsValidRate);
                line.RuleFor(item => item.StockQuantity).GreaterThanOrEqualTo(0);
                line.RuleFor(item => item.BaseUnit).MaximumLength(40);
                line.RuleFor(item => item).Must(item => item.StockQuantity == 0 || (item.ProductId is { } id && id != Guid.Empty
                    && !string.IsNullOrWhiteSpace(item.BaseUnit))).WithMessage("A line that moves stock names its product and base unit.");
            });

            RuleForEach(command => command.Sale.Tenders).ChildRules(tender =>
            {
                tender.RuleFor(item => item.Method).IsInEnum();
                tender.RuleFor(item => item.Amount).Must(amount => amount > 0 && LedgerAmounts.IsValid(amount));
            });

            RuleForEach(command => command.Sale.Charges).ChildRules(charge =>
            {
                charge.RuleFor(item => item.CustomerId).NotEmpty();
                charge.RuleFor(item => item.Amount).Must(amount => amount > 0 && LedgerAmounts.IsValid(amount));
                charge.RuleFor(item => item.DueDate).Must(date => date is null || LedgerValidation.IsLedgerDate(date.Value));
            });

            RuleFor(command => command.Sale).Must(sale => sale.Lines is null || sale.Tenders is null || sale.Charges is null
                    || sale.Lines.Sum(line => line.NetAmount + line.TaxAmount)
                        == sale.Tenders.Sum(tender => tender.Amount) + sale.Charges.Sum(charge => charge.Amount))
                .WithMessage("The tenders and charges must add up to the lines with their tax.");
        });
    }
}
