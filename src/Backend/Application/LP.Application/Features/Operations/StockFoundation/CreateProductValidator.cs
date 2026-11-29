using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed class CreateProductValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.Sku).NotEmpty().MaximumLength(40).Matches("^[A-Za-z0-9-]+$");
            RuleFor(command => command.Request.Name).NotEmpty().MaximumLength(160);
            RuleFor(command => command.Request.Category).Must(value => new[] { "Medicine", "Device", "Consumable", "Retail" }.Contains(value, StringComparer.Ordinal)).WithMessage("Choose a supported category.");
            RuleFor(command => command.Request.BaseUnit).NotEmpty().MaximumLength(30).Matches("^[A-Za-z0-9-]+$");
            RuleFor(command => command.Request.Manufacturer).NotEmpty().MaximumLength(160);
            RuleFor(command => command.Request.RegistrationReference).MaximumLength(100);
            RuleFor(command => command.Request.Source).NotEmpty().MaximumLength(160);
            RuleFor(command => command.Request.SourceVersion).NotEmpty().MaximumLength(80);
            RuleFor(command => command.Request.PermittedUse).NotEmpty().MaximumLength(240);
            RuleFor(command => command.Request.FormulationId).NotEmpty().When(command => command.Request.Category == "Medicine");
            RuleFor(command => command.Request.RegistrationReference).NotEmpty().When(command => command.Request.Category == "Medicine");
            RuleFor(command => command.Request.FormulationId).Null().When(command => command.Request.Category != "Medicine");
        });
    }
}
