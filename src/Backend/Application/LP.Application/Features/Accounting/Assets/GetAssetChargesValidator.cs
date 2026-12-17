using FluentValidation;

namespace LP.Application.Features.Accounting.Assets;

public sealed class GetAssetChargesValidator : AbstractValidator<GetAssetChargesQuery>
{
    public GetAssetChargesValidator()
    {
        RuleFor(query => query.Id).NotEmpty();
    }
}
