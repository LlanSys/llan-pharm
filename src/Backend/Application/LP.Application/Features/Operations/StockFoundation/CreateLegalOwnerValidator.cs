using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed class CreateLegalOwnerValidator : AbstractValidator<CreateLegalOwnerCommand>
{
    public CreateLegalOwnerValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.Code).NotEmpty().MaximumLength(20).Matches("^[A-Za-z0-9-]+$");
            RuleFor(command => command.Request.Name).NotEmpty().MaximumLength(160);
            RuleFor(command => command.Request.RegistrationReference).NotEmpty().MaximumLength(100);
        });
    }
}
