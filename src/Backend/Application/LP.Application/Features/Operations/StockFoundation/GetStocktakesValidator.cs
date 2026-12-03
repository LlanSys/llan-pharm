using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;

public sealed class GetStocktakesValidator : AbstractValidator<GetStocktakesQuery>
{
    public GetStocktakesValidator()
    {
        RuleFor(x => x.LocationId).NotEmpty();
        RuleFor(x => x.Page).InclusiveBetween(0, 10_000);
    }
}
