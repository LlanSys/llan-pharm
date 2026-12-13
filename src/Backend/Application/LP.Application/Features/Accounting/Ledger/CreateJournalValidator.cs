using FluentValidation;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class CreateJournalValidator : AbstractValidator<CreateJournalCommand>
{
    public CreateJournalValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.BookId).NotEmpty();
            RuleFor(command => command.Request.Kind).Must(kind => kind is "Manual" or "Opening").WithMessage("Choose a manual or opening journal.");
            RuleFor(command => command.Request.TransactionDate).Must(LedgerValidation.IsLedgerDate).WithMessage("Choose a date between 2000 and 2100.");
            RuleFor(command => command.Request.Narration).NotEmpty().MaximumLength(500);
            RuleFor(command => command.Request.Lines).NotNull().Must(lines => lines.Count is >= 2 and <= 200).WithMessage("A journal needs between 2 and 200 lines.");
            RuleForEach(command => command.Request.Lines).ChildRules(line =>
            {
                line.RuleFor(item => item.AccountId).NotEmpty();
                line.RuleFor(item => item).Must(item => LedgerValidation.IsOneSided(item.Debit, item.Credit))
                    .WithMessage("Each line needs either a debit or a credit, positive and with at most two decimal places.");
                line.RuleFor(item => item.Narration).MaximumLength(240);
            });
        });
    }
}
