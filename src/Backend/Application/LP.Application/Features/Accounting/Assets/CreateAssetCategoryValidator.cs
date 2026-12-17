using FluentValidation;
using LP.Domain.Features.Accounting.Assets;

namespace LP.Application.Features.Accounting.Assets;

public sealed class CreateAssetCategoryValidator : AbstractValidator<CreateAssetCategoryCommand>
{
    public CreateAssetCategoryValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.BookId).NotEmpty();
            RuleFor(command => command.Request.Name).NotEmpty().MaximumLength(100);
            RuleFor(command => command.Request.AssetAccountId).NotEmpty();
            RuleFor(command => command.Request.UsefulLifeMonths).InclusiveBetween(1, StraightLine.MaxLifeMonths);
        });
    }
}
