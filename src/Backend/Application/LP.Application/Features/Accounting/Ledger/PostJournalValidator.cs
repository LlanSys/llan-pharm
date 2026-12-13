using FluentValidation;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class PostJournalValidator : AbstractValidator<PostJournalCommand>
{
    public PostJournalValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}
