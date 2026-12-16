using FluentValidation;

namespace LP.Application.Features.Accounting.Cash;

public sealed class CreateCashAccountValidator : AbstractValidator<CreateCashAccountCommand>
{
    public CreateCashAccountValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.BookId).NotEmpty();
            RuleFor(command => command.Request.AccountId).NotEmpty();
            RuleFor(command => command.Request.Kind).Must(CashRules.IsAccountKind).WithMessage("Choose Bank, Mpesa or Cash.");
            RuleFor(command => command.Request.Name).NotEmpty().MaximumLength(120);
            RuleFor(command => command.Request.AccountNumber).MaximumLength(40);
            RuleFor(command => command.Request.Layout!).SetValidator(new StatementLayoutValidator()).When(command => command.Request.Layout is not null);
        });
    }
}
