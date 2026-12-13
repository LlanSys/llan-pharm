using FluentValidation;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class GetTrialBalanceValidator : AbstractValidator<GetTrialBalanceQuery>
{
    public GetTrialBalanceValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
        RuleFor(query => query).Must(query => LedgerValidation.IsRange(query.From, query.To)).WithMessage("Choose a date range of at most ten years, ending on or after its start.");
    }
}
