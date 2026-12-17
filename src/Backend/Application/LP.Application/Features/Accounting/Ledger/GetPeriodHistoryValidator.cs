using FluentValidation;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class GetPeriodHistoryValidator : AbstractValidator<GetPeriodHistoryQuery>
{
    public GetPeriodHistoryValidator()
    {
        RuleFor(query => query.PeriodId).NotEmpty();
    }
}
