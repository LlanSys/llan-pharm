using FluentValidation;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class ReopenPeriodValidator : AbstractValidator<ReopenPeriodCommand>
{
    public ReopenPeriodValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () => RuleFor(command => command.Request.Reason).NotEmpty().MaximumLength(240));
    }
}
