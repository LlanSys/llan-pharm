using FluentValidation;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class GetCloseChecklistValidator : AbstractValidator<GetCloseChecklistQuery>
{
    public GetCloseChecklistValidator()
    {
        RuleFor(query => query.PeriodId).NotEmpty();
    }
}
