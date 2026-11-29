using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed class GetBatchesValidator : AbstractValidator<GetBatchesQuery>
{
    public GetBatchesValidator()
    {
        RuleFor(query => query.Page).InclusiveBetween(0, 10000);
    }
}
