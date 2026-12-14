using FluentValidation;

namespace LP.Application.Features.Accounting.Tax;

public sealed class GetVatSummaryValidator : AbstractValidator<GetVatSummaryQuery>
{
    public GetVatSummaryValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
        RuleFor(query => query.PeriodId).NotEmpty();
    }
}
