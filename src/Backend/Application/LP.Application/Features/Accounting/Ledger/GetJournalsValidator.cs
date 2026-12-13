using FluentValidation;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class GetJournalsValidator : AbstractValidator<GetJournalsQuery>
{
    public GetJournalsValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
        RuleFor(query => query.Page).InclusiveBetween(0, 10000);
        RuleFor(query => query.Status).Must(LedgerValidation.IsJournalStatusFilter).WithMessage("Choose Draft, Posted or Discarded.");
    }
}
