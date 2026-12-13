using FluentValidation;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class CreateBookValidator : AbstractValidator<CreateBookCommand>
{
    public CreateBookValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.LegalOwnerId).NotEmpty();
            RuleFor(command => command.Request.Code).NotEmpty().MaximumLength(20).Matches("^[A-Za-z0-9-]+$");
            RuleFor(command => command.Request.FirstYear).InclusiveBetween(2000, 2100);
        });
    }
}
