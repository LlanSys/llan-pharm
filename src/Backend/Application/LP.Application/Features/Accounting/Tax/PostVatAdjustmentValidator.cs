using FluentValidation;

namespace LP.Application.Features.Accounting.Tax;

public sealed class PostVatAdjustmentValidator : AbstractValidator<PostVatAdjustmentCommand>
{
    public PostVatAdjustmentValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}
