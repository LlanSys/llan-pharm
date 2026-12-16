using FluentValidation;
using LP.Application.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Cash.Enums;
using LP.Domain.Features.Accounting.Ledger;

namespace LP.Application.Features.Accounting.Cash;

public sealed class CreateCashTransactionValidator : AbstractValidator<CreateCashTransactionCommand>
{
    public CreateCashTransactionValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.BookId).NotEmpty();
            RuleFor(command => command.Request.Kind).Must(CashRules.IsTransactionKind).WithMessage("Choose Receipt, Payment or Transfer.");
            RuleFor(command => command.Request.CashAccountId).NotEmpty();
            RuleFor(command => command.Request.TransactionDate).Must(LedgerValidation.IsLedgerDate);
            RuleFor(command => command.Request.Reference).NotEmpty().MaximumLength(60);
            RuleFor(command => command.Request.Narration).NotEmpty().MaximumLength(300);
            RuleFor(command => command.Request.Amount).Must(amount => amount > 0 && LedgerAmounts.IsValid(amount))
                .WithMessage("Enter a positive amount with at most two decimals.");

            RuleFor(command => command.Request)
                .Must(request => request.Kind == nameof(CashTransactionKind.Transfer)
                    ? request.ToCashAccountId.HasValue && request.ToCashAccountId != request.CashAccountId && !request.CounterAccountId.HasValue
                    : request.CounterAccountId.HasValue && !request.ToCashAccountId.HasValue)
                .WithMessage("A transfer goes to another cash account; a receipt or payment names the ledger account it is for.");
        });
    }
}
