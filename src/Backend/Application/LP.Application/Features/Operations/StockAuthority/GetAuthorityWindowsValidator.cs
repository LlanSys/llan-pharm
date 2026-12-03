using FluentValidation;
namespace LP.Application.Features.Operations.StockAuthority;

public sealed class GetAuthorityWindowsValidator : AbstractValidator<GetAuthorityWindowsQuery>
{
    public GetAuthorityWindowsValidator()
    {
        RuleFor(x => x.Page).InclusiveBetween(0, 10000);
    }
}
