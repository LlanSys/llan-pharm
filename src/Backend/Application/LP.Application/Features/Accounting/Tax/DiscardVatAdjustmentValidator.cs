using FluentValidation;

namespace LP.Application.Features.Accounting.Tax;

public sealed class DiscardVatAdjustmentValidator : AbstractValidator<DiscardVatAdjustmentCommand>
{
    public DiscardVatAdjustmentValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}
