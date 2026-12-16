using FluentValidation;

namespace LP.Application.Features.Accounting.Receivables;

public sealed class ProcessSourcePostingsValidator : AbstractValidator<ProcessSourcePostingsCommand>
{
    public ProcessSourcePostingsValidator()
    {
        RuleFor(command => command).NotNull();
    }
}
