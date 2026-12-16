using FluentValidation;
using LP.Domain.Features.Accounting.Ledger;

namespace LP.Application.Features.Accounting.Receivables;

public sealed class GetCustomerCreditValidator : AbstractValidator<GetCustomerCreditQuery>
{
    public GetCustomerCreditValidator()
    {
        RuleFor(query => query.CustomerId).NotEmpty();
        RuleFor(query => query.Amount).Must(amount => amount > 0 && LedgerAmounts.IsValid(amount))
            .WithMessage("Enter a positive amount with at most two decimals.");
    }
}
