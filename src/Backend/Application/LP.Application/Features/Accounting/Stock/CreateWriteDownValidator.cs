using FluentValidation;
using LP.Application.Features.Accounting.Ledger;
using LP.SharedKernel.Features.Accounting.Stock.Dtos;

namespace LP.Application.Features.Accounting.Stock;

public sealed class CreateWriteDownValidator : AbstractValidator<CreateWriteDownCommand>
{
    public CreateWriteDownValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.BookId).NotEmpty();
            RuleFor(command => command.Request.BranchId).NotEmpty();
            RuleFor(command => command.Request.ProductId).NotEmpty();
            RuleFor(command => command.Request.Amount).Must(amount => amount > 0 && LP.Domain.Features.Accounting.Ledger.LedgerAmounts.IsValid(amount))
                .WithMessage("Enter a positive amount with at most two decimals.");
            RuleFor(command => command.Request.TransactionDate).Must(LedgerValidation.IsLedgerDate);
            RuleFor(command => command.Request.Reason).NotEmpty().MaximumLength(500);
        });
    }
}
