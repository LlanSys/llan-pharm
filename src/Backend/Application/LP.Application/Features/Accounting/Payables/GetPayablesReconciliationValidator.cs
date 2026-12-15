using FluentValidation;
using LP.Application.Features.Accounting.Ledger;

namespace LP.Application.Features.Accounting.Payables;

public sealed class GetPayablesReconciliationValidator : AbstractValidator<GetPayablesReconciliationQuery>
{
    public GetPayablesReconciliationValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
        RuleFor(query => query.AsAt).Must(LedgerValidation.IsLedgerDate);
    }
}
