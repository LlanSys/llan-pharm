using FluentValidation;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class GetAccountLedgerValidator : AbstractValidator<GetAccountLedgerQuery>
{
    public GetAccountLedgerValidator()
    {
        RuleFor(query => query.AccountId).NotEmpty();
        RuleFor(query => query).Must(query => LedgerValidation.IsRange(query.From, query.To)).WithMessage("Choose a date range of at most ten years, ending on or after its start.");
    }
}
