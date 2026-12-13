using FluentValidation;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class CreateAccountValidator : AbstractValidator<CreateAccountCommand>
{
    public CreateAccountValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.BookId).NotEmpty();
            RuleFor(command => command.Request.Code).NotEmpty().MaximumLength(20).Matches("^[A-Za-z0-9.-]+$");
            RuleFor(command => command.Request.Name).NotEmpty().MaximumLength(160);
            RuleFor(command => command.Request.Type).Must(LedgerValidation.IsAccountType).WithMessage("Choose Asset, Liability, Equity, Income or Expense.");
        });
    }
}
