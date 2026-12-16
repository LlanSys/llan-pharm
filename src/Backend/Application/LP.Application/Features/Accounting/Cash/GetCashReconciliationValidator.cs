using FluentValidation;
using LP.Application.Features.Accounting.Ledger;

namespace LP.Application.Features.Accounting.Cash;

public sealed class GetCashReconciliationValidator : AbstractValidator<GetCashReconciliationQuery>
{
    public GetCashReconciliationValidator()
    {
        RuleFor(query => query.CashAccountId).NotEmpty();
        RuleFor(query => query.AsAt).Must(LedgerValidation.IsLedgerDate);
    }
}
