using FluentValidation;
namespace LP.Application.Features.Operations.StockAuthority;

public sealed class GetStockAllocationsValidator : AbstractValidator<GetStockAllocationsQuery>
{
    public GetStockAllocationsValidator()
    {
        RuleFor(x => x.Page).InclusiveBetween(0, 10000);
    }
}
