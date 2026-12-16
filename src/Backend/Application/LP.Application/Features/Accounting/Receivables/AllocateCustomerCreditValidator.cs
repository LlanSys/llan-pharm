using FluentValidation;
using LP.Application.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger;

namespace LP.Application.Features.Accounting.Receivables;

public sealed class AllocateCustomerCreditValidator : AbstractValidator<AllocateCustomerCreditCommand>
{
    public AllocateCustomerCreditValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.SourceId).NotEmpty();
            RuleFor(command => command.Request.InvoiceId).NotEmpty();
            RuleFor(command => command.Request.Amount).Must(amount => amount > 0 && LedgerAmounts.IsValid(amount))
                .WithMessage("Enter a positive amount with at most two decimals.");

            RuleFor(command => command.Request.Date).Must(LedgerValidation.IsLedgerDate);
        });
    }
}
