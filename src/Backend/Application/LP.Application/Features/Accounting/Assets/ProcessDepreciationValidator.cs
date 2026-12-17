using FluentValidation;

namespace LP.Application.Features.Accounting.Assets;

public sealed class ProcessDepreciationValidator : AbstractValidator<ProcessDepreciationCommand>
{
    public ProcessDepreciationValidator()
    {
        RuleFor(command => command).NotNull();
    }
}
