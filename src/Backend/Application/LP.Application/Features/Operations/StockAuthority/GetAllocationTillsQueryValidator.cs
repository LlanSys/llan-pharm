using FluentValidation;
namespace LP.Application.Features.Operations.StockAuthority;

public sealed class GetAllocationTillsQueryValidator : AbstractValidator<GetAllocationTillsQuery>
{
    public GetAllocationTillsQueryValidator()
    {
        RuleFor(x => x.Page).InclusiveBetween(0, 10000);
    }
}
