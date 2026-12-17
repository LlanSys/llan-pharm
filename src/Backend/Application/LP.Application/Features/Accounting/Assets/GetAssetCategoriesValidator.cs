using FluentValidation;

namespace LP.Application.Features.Accounting.Assets;

public sealed class GetAssetCategoriesValidator : AbstractValidator<GetAssetCategoriesQuery>
{
    public GetAssetCategoriesValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
    }
}
