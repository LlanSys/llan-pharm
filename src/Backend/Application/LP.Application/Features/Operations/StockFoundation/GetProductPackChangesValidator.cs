using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;

public sealed class GetProductPackChangesValidator : AbstractValidator<GetProductPackChangesQuery>
{
    public GetProductPackChangesValidator()
    {
        RuleFor(x => x.PackId).NotEmpty();
        RuleFor(x => x.Page).InclusiveBetween(0, 10_000);
    }
}
