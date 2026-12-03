using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed class CreateLocationValidator : AbstractValidator<CreateLocationCommand>
{
    public CreateLocationValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.BranchId).NotEmpty();
            RuleFor(command => command.Request.Code).NotEmpty().MaximumLength(20).Matches("^[A-Za-z0-9-]+$");
            RuleFor(command => command.Request.Name).NotEmpty().MaximumLength(120);
            RuleFor(command => command.Request.Kind).Must(value => new[] { "Available", "Quarantine" }.Contains(value, StringComparer.Ordinal)).WithMessage("Choose a supported kind.");
        });
    }
}
