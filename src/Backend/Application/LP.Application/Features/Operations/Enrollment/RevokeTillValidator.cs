using FluentValidation;
namespace LP.Application.Features.Operations.Enrollment;

public sealed class RevokeTillValidator : AbstractValidator<RevokeTillCommand>
{
    public RevokeTillValidator()
    {
        RuleFor(command => command.DeviceId).NotEmpty();
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () => RuleFor(command => command.Request.Reason).NotEmpty().MaximumLength(240));
    }
}
