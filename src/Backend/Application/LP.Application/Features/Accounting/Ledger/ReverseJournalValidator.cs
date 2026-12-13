using FluentValidation;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class ReverseJournalValidator : AbstractValidator<ReverseJournalCommand>
{
    public ReverseJournalValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.TransactionDate).Must(LedgerValidation.IsLedgerDate).WithMessage("Choose a date between 2000 and 2100.");
            RuleFor(command => command.Request.Reason).NotEmpty().MaximumLength(240);
        });
    }
}
