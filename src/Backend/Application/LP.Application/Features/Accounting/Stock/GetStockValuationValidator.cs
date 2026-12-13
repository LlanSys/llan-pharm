using FluentValidation;
using LP.Application.Features.Accounting.Ledger;
using LP.SharedKernel.Features.Accounting.Stock.Dtos;

namespace LP.Application.Features.Accounting.Stock;

public sealed class GetStockValuationValidator : AbstractValidator<GetStockValuationQuery>
{
    public GetStockValuationValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
        RuleFor(query => query.BranchId).Must(id => id is null || id != Guid.Empty);
    }
}
