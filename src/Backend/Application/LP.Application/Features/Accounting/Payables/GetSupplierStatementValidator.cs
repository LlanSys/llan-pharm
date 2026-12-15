using FluentValidation;
using LP.Application.Features.Accounting.Ledger;

namespace LP.Application.Features.Accounting.Payables;

public sealed class GetSupplierStatementValidator : AbstractValidator<GetSupplierStatementQuery>
{
    public GetSupplierStatementValidator()
    {
        RuleFor(query => query.SupplierId).NotEmpty();
        RuleFor(query => query).Must(query => LedgerValidation.IsRange(query.From, query.To)).WithMessage("Choose a date range of at most ten years.");
    }
}
