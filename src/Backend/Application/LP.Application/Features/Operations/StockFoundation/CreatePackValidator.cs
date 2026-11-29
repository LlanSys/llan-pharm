using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed class CreatePackValidator : AbstractValidator<CreatePackCommand>
{
    public CreatePackValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.ProductId).NotEmpty();
            RuleFor(command => command.Request.Name).NotEmpty().MaximumLength(100);
            RuleFor(command => command.Request.UnitsPerPack).InclusiveBetween(1, 1_000_000_000);
            RuleFor(command => command.Request.BaseUnit).NotEmpty().MaximumLength(30).Matches("^[A-Za-z0-9-]+$");
            RuleFor(command => command.Request.Barcode).MaximumLength(80);
        });
    }
}
