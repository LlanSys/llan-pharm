using FluentValidation;

namespace LP.Application.Features.Accounting.Cash;

public sealed class GetBankStatementsValidator : AbstractValidator<GetBankStatementsQuery>
{
    public GetBankStatementsValidator()
    {
        RuleFor(query => query.CashAccountId).NotEmpty();
    }
}
