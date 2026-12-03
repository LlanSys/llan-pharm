using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed class GetLocationsValidator : AbstractValidator<GetLocationsQuery>
{
    public GetLocationsValidator()
    {
        RuleFor(query => query.Page).InclusiveBetween(0, 10000);
    }
}
