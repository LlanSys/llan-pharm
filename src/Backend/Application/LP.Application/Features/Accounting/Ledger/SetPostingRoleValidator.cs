using FluentValidation;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class SetPostingRoleValidator : AbstractValidator<SetPostingRoleCommand>
{
    public SetPostingRoleValidator()
    {
        RuleFor(command => command.BookId).NotEmpty();
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.Role).Must(LedgerValidation.IsPostingRole).WithMessage("Choose a supported posting role.");
            RuleFor(command => command.Request.AccountId).NotEmpty();
        });
    }
}
