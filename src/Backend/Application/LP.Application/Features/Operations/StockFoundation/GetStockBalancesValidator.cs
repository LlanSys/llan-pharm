using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed class GetStockBalancesValidator : AbstractValidator<GetStockBalancesQuery>
{
    public GetStockBalancesValidator()
    {
        RuleFor(query => query.Page).InclusiveBetween(0, 10000);
    }
}
