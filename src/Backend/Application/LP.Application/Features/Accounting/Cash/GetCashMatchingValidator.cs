using FluentValidation;

namespace LP.Application.Features.Accounting.Cash;

public sealed class GetCashMatchingValidator : AbstractValidator<GetCashMatchingQuery>
{
    public GetCashMatchingValidator()
    {
        RuleFor(query => query.CashAccountId).NotEmpty();
    }
}
