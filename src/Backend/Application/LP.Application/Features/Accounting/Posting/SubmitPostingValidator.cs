using FluentValidation;
using LP.Application.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger;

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
                .Must(kind => kind is not (JournalSources.Manual or JournalSources.Opening or JournalSources.Reversal))
                .WithMessage("Manual, opening and reversal journals are not automatic sources.");
            RuleFor(command => command.Request.SourceKey).NotEmpty().MaximumLength(200);
            RuleFor(command => command.Request.TransactionDate).Must(LedgerValidation.IsLedgerDate);
            RuleFor(command => command.Request.Narration).NotEmpty().MaximumLength(500);
            RuleFor(command => command.Request.Lines).NotNull().Must(lines => lines.Count is >= 2 and <= 500);
            RuleForEach(command => command.Request.Lines).ChildRules(line =>
            {
                line.RuleFor(item => item.Role).Must(LedgerValidation.IsPostingRole).WithMessage("Use a supported posting role.");
                line.RuleFor(item => item).Must(item => LedgerValidation.IsOneSided(item.Debit, item.Credit));
                line.RuleFor(item => item.Narration).MaximumLength(240);
            });
        });
    }
}
