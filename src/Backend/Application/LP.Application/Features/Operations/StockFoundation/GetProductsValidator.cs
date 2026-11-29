using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed class GetProductsValidator : AbstractValidator<GetProductsQuery>
{
    public GetProductsValidator()
    {
        RuleFor(query => query.Page).InclusiveBetween(0, 10000);
        RuleFor(query => query.Search).NotNull().MaximumLength(160);
    }
}
