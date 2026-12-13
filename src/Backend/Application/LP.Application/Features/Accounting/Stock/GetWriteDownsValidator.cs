using FluentValidation;
using LP.Application.Features.Accounting.Ledger;
using LP.SharedKernel.Features.Accounting.Stock.Dtos;

namespace LP.Application.Features.Accounting.Stock;

public sealed class GetWriteDownsValidator : AbstractValidator<GetWriteDownsQuery>
{
    public GetWriteDownsValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
    }
}
