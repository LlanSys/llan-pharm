using FluentValidation;
using LP.Application.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger;

namespace LP.Application.Features.Accounting.Posting;

public sealed class SubmitSettlementValidator : AbstractValidator<SubmitSettlementCommand>
{
    public SubmitSettlementValidator()
    {
        RuleFor(command => command.Settlement).NotNull();
        When(command => command.Settlement is not null, () =>
        {
            RuleFor(command => command.Settlement.LegalOwnerId).NotEmpty();
            RuleFor(command => command.Settlement.SettlementKey).NotEmpty().MaximumLength(200);
            RuleFor(command => command.Settlement.Reference).NotEmpty().MaximumLength(60);
            RuleFor(command => command.Settlement.Provider).IsInEnum();
            RuleFor(command => command.Settlement.CashAccountId).NotEmpty();
            RuleFor(command => command.Settlement.TransactionDate).Must(LedgerValidation.IsLedgerDate);
            RuleFor(command => command.Settlement.NetAmount).Must(LedgerAmounts.IsValid);
            RuleFor(command => command.Settlement.Lines).NotNull().Must(lines => lines is { Count: > 0 and <= 200 })
                .WithMessage("A settlement has between one and 200 branch lines.");

            RuleForEach(command => command.Settlement.Lines).ChildRules(line =>
            {
                line.RuleFor(item => item.BranchId).NotEmpty();
                line.RuleFor(item => item.GrossAmount).Must(amount => amount > 0 && LedgerAmounts.IsValid(amount));
                line.RuleFor(item => item.FeeAmount).Must(LedgerAmounts.IsValid);
                line.RuleFor(item => item).Must(item => item.FeeAmount <= item.GrossAmount).WithMessage("A fee cannot pass what it is charged on.");
            });

            RuleFor(command => command.Settlement).Must(settlement => settlement.Lines is null
                    || settlement.Lines.Sum(line => line.GrossAmount - line.FeeAmount) == settlement.NetAmount)
                .WithMessage("The net amount must equal the gross amounts less the fees.");
        });
    }
}
