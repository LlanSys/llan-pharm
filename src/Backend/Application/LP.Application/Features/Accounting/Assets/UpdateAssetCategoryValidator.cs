using FluentValidation;
using LP.Domain.Features.Accounting.Assets;

namespace LP.Application.Features.Accounting.Assets;

public sealed class UpdateAssetCategoryValidator : AbstractValidator<UpdateAssetCategoryCommand>
{
    public UpdateAssetCategoryValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.Name).NotEmpty().MaximumLength(100);
            RuleFor(command => command.Request.UsefulLifeMonths).InclusiveBetween(1, StraightLine.MaxLifeMonths);
        });
    }
}
