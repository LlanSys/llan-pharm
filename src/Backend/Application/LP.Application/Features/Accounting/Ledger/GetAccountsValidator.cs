using FluentValidation;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class GetAccountsValidator : AbstractValidator<GetAccountsQuery>
{
    public GetAccountsValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
    }
}
