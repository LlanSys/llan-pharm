using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;

public sealed class GetReorderProposalValidator : AbstractValidator<GetReorderProposalQuery>
{
    public GetReorderProposalValidator()
    {
        RuleFor(x => x.LocationId).NotEmpty();
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Minimum).InclusiveBetween(0, 1_000_000_000);
        RuleFor(x => x.Target).GreaterThan(0).GreaterThanOrEqualTo(x => x.Minimum).LessThanOrEqualTo(1_000_000_000);
    }
}
