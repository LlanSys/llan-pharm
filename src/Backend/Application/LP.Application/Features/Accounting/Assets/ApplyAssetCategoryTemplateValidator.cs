using FluentValidation;

namespace LP.Application.Features.Accounting.Assets;

public sealed class ApplyAssetCategoryTemplateValidator : AbstractValidator<ApplyAssetCategoryTemplateCommand>
{
    public ApplyAssetCategoryTemplateValidator()
    {
        RuleFor(command => command.BookId).NotEmpty();
    }
}
