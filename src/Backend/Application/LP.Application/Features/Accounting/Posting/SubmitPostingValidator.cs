using FluentValidation;
using LP.Application.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Tax.Entities;

namespace LP.Application.Features.Accounting.Posting;

public sealed class SubmitPostingValidator : AbstractValidator<SubmitPostingCommand>
{
    public SubmitPostingValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.LegalOwnerId).NotEmpty();
            RuleFor(command => command.Request.SourceKind).NotEmpty().MaximumLength(60)
                .Must(kind => !JournalSources.IsLedgerOwned(kind?.Trim() ?? ""))
                .WithMessage("This kind of journal is posted by the ledger itself or through its own contract.");

            RuleFor(command => command.Request.SourceKey).NotEmpty().MaximumLength(200);
            RuleFor(command => command.Request.TransactionDate).Must(LedgerValidation.IsLedgerDate);
            RuleFor(command => command.Request.Narration).NotEmpty().MaximumLength(500);
            RuleFor(command => command.Request.Lines).NotNull().Must(lines => lines.Count is >= 2 and <= 500);
            RuleForEach(command => command.Request.Lines).ChildRules(line =>
            {
                line.RuleFor(item => item.Role).Must(LedgerValidation.IsPostingRole).WithMessage("Use a supported posting role.");
                line.RuleFor(item => item.Role).Must(role => role is not (PostingRoles.TradeReceivables or PostingRoles.SchemeReceivables
                    or PostingRoles.CustomerDeposits)).WithMessage("Receivables and customer deposits post through the sales contract and customer receipts.");

                line.RuleFor(item => item).Must(item => LedgerValidation.IsOneSided(item.Debit, item.Credit));
                line.RuleFor(item => item.Narration).MaximumLength(240);
                line.When(item => item.Tax is not null, () =>
                {
                    line.RuleFor(item => item.Tax!.TaxCodeId).NotEmpty();
                    line.RuleFor(item => item.Tax!.Direction).IsInEnum();
                    line.RuleFor(item => item.Tax!.RatePercent).Must(TaxRate.IsValidRate);
                    line.RuleFor(item => item.Tax!.TaxableAmount).Must(LedgerAmounts.IsValid);
                    line.RuleFor(item => item.Tax!.TaxAmount).Must(LedgerAmounts.IsValid);
                });
            });
        });
    }
}
