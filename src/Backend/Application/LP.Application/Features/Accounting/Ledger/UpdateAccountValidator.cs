using FluentValidation;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class UpdateAccountValidator : AbstractValidator<UpdateAccountCommand>
{
    public UpdateAccountValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () => RuleFor(command => command.Request.Name).NotEmpty().MaximumLength(160));
    }
}
