using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;

public sealed class GetCatalogProductChangesValidator : AbstractValidator<GetCatalogProductChangesQuery>
{
    public GetCatalogProductChangesValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Page).InclusiveBetween(0, 10_000);
    }
}
