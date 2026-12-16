using FluentValidation;
using LP.Application.Features.Accounting.Ledger;

namespace LP.Application.Features.Accounting.Receivables;

public sealed class GetReceivablesReconciliationValidator : AbstractValidator<GetReceivablesReconciliationQuery>
{
    public GetReceivablesReconciliationValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
        RuleFor(query => query.AsAt).Must(LedgerValidation.IsLedgerDate);
    }
}
