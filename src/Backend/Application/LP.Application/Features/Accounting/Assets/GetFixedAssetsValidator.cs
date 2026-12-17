using FluentValidation;

namespace LP.Application.Features.Accounting.Assets;

public sealed class GetFixedAssetsValidator : AbstractValidator<GetFixedAssetsQuery>
{
    public GetFixedAssetsValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
        RuleFor(query => query.Status).Must(AssetValidation.IsAssetStatusFilter).WithMessage("Choose an asset status.");
    }
}
