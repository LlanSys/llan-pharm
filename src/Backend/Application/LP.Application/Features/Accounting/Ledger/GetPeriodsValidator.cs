using FluentValidation;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class GetPeriodsValidator : AbstractValidator<GetPeriodsQuery>
{
    public GetPeriodsValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
    }
}
