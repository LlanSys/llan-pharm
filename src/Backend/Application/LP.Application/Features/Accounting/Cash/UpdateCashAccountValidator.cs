using FluentValidation;

namespace LP.Application.Features.Accounting.Cash;

public sealed class UpdateCashAccountValidator : AbstractValidator<UpdateCashAccountCommand>
{
    public UpdateCashAccountValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.Name).NotEmpty().MaximumLength(120);
            RuleFor(command => command.Request.AccountNumber).MaximumLength(40);
            RuleFor(command => command.Request.Layout!).SetValidator(new StatementLayoutValidator()).When(command => command.Request.Layout is not null);
        });
    }
}
