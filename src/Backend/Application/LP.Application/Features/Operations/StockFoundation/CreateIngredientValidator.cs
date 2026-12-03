using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed class CreateIngredientValidator : AbstractValidator<CreateIngredientCommand>
{
    public CreateIngredientValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.Code).NotEmpty().MaximumLength(40).Matches("^[A-Za-z0-9-]+$");
            RuleFor(command => command.Request.Name).NotEmpty().MaximumLength(160);
        });
    }
}
