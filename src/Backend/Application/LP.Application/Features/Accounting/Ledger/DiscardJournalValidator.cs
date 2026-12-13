using FluentValidation;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class DiscardJournalValidator : AbstractValidator<DiscardJournalCommand>
{
    public DiscardJournalValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}
