using FluentValidation;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class GetJournalValidator : AbstractValidator<GetJournalQuery>
{
    public GetJournalValidator()
    {
        RuleFor(query => query.Id).NotEmpty();
    }
}
