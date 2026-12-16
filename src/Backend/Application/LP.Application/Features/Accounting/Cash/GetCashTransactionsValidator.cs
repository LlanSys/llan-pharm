using FluentValidation;

namespace LP.Application.Features.Accounting.Cash;

public sealed class GetCashTransactionsValidator : AbstractValidator<GetCashTransactionsQuery>
{
    public GetCashTransactionsValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
        RuleFor(query => query.Status).Must(status => status is null || CashRules.IsStatus(status)).WithMessage("Choose Draft, Posted or Discarded.");
    }
}
