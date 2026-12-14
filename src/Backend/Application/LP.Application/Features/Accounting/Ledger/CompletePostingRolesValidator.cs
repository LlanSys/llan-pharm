using FluentValidation;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class CompletePostingRolesValidator : AbstractValidator<CompletePostingRolesCommand>
{
    public CompletePostingRolesValidator()
    {
        RuleFor(command => command.BookId).NotEmpty();
    }
}
