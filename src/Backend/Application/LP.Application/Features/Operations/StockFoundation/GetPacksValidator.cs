using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed class GetPacksValidator : AbstractValidator<GetPacksQuery>
{
    public GetPacksValidator()
    {
        RuleFor(query => query.Page).InclusiveBetween(0, 10000);
    }
}
