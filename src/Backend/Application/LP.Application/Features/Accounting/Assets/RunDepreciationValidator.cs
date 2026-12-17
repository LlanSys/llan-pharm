using FluentValidation;

namespace LP.Application.Features.Accounting.Assets;

public sealed class RunDepreciationValidator : AbstractValidator<RunDepreciationCommand>
{
    public RunDepreciationValidator()
    {
        RuleFor(command => command.BookId).NotEmpty();
    }
}
