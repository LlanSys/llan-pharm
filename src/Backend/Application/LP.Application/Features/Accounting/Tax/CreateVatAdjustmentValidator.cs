using FluentValidation;
using LP.Application.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger;

namespace LP.Application.Features.Accounting.Tax;

public sealed class CreateVatAdjustmentValidator : AbstractValidator<CreateVatAdjustmentCommand>
{
    public CreateVatAdjustmentValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.BookId).NotEmpty();
            RuleFor(command => command.Request.Side).Must(TaxRules.IsDirection).WithMessage("Choose Output or Input.");
            RuleFor(command => command.Request.Amount).Must(amount => amount > 0 && LedgerAmounts.IsValid(amount))
                .WithMessage("Enter a positive amount with at most two decimals.");
            RuleFor(command => command.Request.CounterAccountId).NotEmpty();
            RuleFor(command => command.Request.TransactionDate).Must(LedgerValidation.IsLedgerDate);
            RuleFor(command => command.Request.Reason).NotEmpty().MaximumLength(500);
        });
    }
}
