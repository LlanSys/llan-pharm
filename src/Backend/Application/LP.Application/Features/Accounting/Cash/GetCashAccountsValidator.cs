using FluentValidation;

namespace LP.Application.Features.Accounting.Cash;

public sealed class GetCashAccountsValidator : AbstractValidator<GetCashAccountsQuery>
{
    public GetCashAccountsValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
    }
}
