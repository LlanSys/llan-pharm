using FluentValidation;
namespace LP.Application.Features.Operations.StockAuthority;

public sealed class GetStockBudgetReturnsQueryValidator : AbstractValidator<GetStockBudgetReturnsQuery>
{
    public GetStockBudgetReturnsQueryValidator()
    {
        RuleFor(x => x.Page).InclusiveBetween(0, 10000);
    }
}
