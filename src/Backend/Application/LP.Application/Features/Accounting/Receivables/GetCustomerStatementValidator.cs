using FluentValidation;
using LP.Application.Features.Accounting.Ledger;

namespace LP.Application.Features.Accounting.Receivables;

public sealed class GetCustomerStatementValidator : AbstractValidator<GetCustomerStatementQuery>
{
    public GetCustomerStatementValidator()
    {
        RuleFor(query => query.CustomerId).NotEmpty();
        RuleFor(query => query).Must(query => LedgerValidation.IsRange(query.From, query.To)).WithMessage("Choose a valid date range of at most ten years.");
    }
}
