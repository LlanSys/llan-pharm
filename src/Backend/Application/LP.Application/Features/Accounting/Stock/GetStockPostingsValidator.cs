using FluentValidation;
using LP.Application.Features.Accounting.Ledger;
using LP.SharedKernel.Features.Accounting.Stock.Dtos;

namespace LP.Application.Features.Accounting.Stock;

public sealed class GetStockPostingsValidator : AbstractValidator<GetStockPostingsQuery>
{
    public GetStockPostingsValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
        RuleFor(query => query.Status).Must(status => StockPostingStatuses.Filters.Contains(status, StringComparer.Ordinal))
            .WithMessage("Choose open, pending, failed, posted or ignored.");
        RuleFor(query => query.Page).InclusiveBetween(0, 10_000);
    }
}
