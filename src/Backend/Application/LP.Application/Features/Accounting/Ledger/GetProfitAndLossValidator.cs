using FluentValidation;
using LP.Domain.Features.Accounting.Ledger.Entities;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class GetProfitAndLossValidator : AbstractValidator<GetProfitAndLossQuery>
{
    public GetProfitAndLossValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
        RuleFor(query => query.Year).InclusiveBetween(2000, 2100);
        RuleFor(query => query.PeriodNumber).InclusiveBetween(1, FiscalPeriod.AdjustmentNumber);
    }
}
