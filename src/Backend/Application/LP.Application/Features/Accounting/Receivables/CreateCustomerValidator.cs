using FluentValidation;
using LP.Domain.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Payables;

namespace LP.Application.Features.Accounting.Receivables;

public sealed class CreateCustomerValidator : AbstractValidator<CreateCustomerCommand>
{
    public CreateCustomerValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.BookId).NotEmpty();
            RuleFor(command => command.Request.Code).NotEmpty().MaximumLength(20).Matches("^[A-Za-z0-9][A-Za-z0-9-]*$")
                .WithMessage("Use letters, digits and hyphens for the customer code.");

            RuleFor(command => command.Request.Kind).Must(ReceivablesValidation.IsCustomerKind).WithMessage("Choose a credit customer or a scheme.");
            RuleFor(command => command.Request.Name).NotEmpty().MaximumLength(160);
            RuleFor(command => command.Request.KraPin).Must(pin => string.IsNullOrWhiteSpace(pin) || PayablesRules.IsKraPin(pin.Trim()))
                .WithMessage("A KRA PIN is a letter, nine digits and a letter, for example P051234567X.");

            RuleFor(command => command.Request.PaymentTermsDays).InclusiveBetween(0, PayablesRules.MaxTermsDays);
            RuleFor(command => command.Request.CreditLimit).Must(limit => limit is null || LedgerAmounts.IsValid(limit.Value))
                .WithMessage("Enter a credit limit of zero or more with at most two decimals, or leave it empty for no limit.");
        });
    }
}
