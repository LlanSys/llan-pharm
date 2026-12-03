using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed class GetIngredientsValidator : AbstractValidator<GetIngredientsQuery>
{
    public GetIngredientsValidator()
    {
        RuleFor(query => query.Page).InclusiveBetween(0, 10000);
    }
}
