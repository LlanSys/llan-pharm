using FluentValidation;
using LP.Application.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger;

namespace LP.Application.Features.Accounting.Cash;

public sealed class ImportBankStatementValidator : AbstractValidator<ImportBankStatementCommand>
{
    public ImportBankStatementValidator()
    {
        RuleFor(command => command.CashAccountId).NotEmpty();
        RuleFor(command => command.FileName).NotEmpty().MaximumLength(200);
        RuleFor(command => command.Content).NotNull();
        RuleFor(command => command.Length).InclusiveBetween(1, ImportBankStatementCommand.MaxFileBytes).WithMessage("Choose a CSV file of at most 2 MB.");
        RuleFor(command => command).Must(command => LedgerValidation.IsRange(command.FromDate, command.ToDate))
            .WithMessage("The statement ends on or after the day it starts.");

        RuleFor(command => command.OpeningBalance).Must(amount => LedgerAmounts.IsValid(Math.Abs(amount))).WithMessage("Enter the opening balance with at most two decimals.");
        RuleFor(command => command.ClosingBalance).Must(amount => LedgerAmounts.IsValid(Math.Abs(amount))).WithMessage("Enter the closing balance with at most two decimals.");
    }
}
