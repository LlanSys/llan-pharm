using FluentValidation;
using LP.Application.Features.Accounting.Ledger;

namespace LP.Application.Features.Accounting.Receivables;

public sealed class GetAgedReceivablesValidator : AbstractValidator<GetAgedReceivablesQuery>
{
    public GetAgedReceivablesValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
        RuleFor(query => query.AsAt).Must(LedgerValidation.IsLedgerDate);
    }
}
