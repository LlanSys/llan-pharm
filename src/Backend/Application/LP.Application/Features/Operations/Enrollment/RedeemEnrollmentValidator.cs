using FluentValidation;
namespace LP.Application.Features.Operations.Enrollment;

public sealed class RedeemEnrollmentValidator : AbstractValidator<RedeemEnrollmentCommand>
{
    public RedeemEnrollmentValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.DeviceId).NotEmpty();
            RuleFor(command => command.Request.InstallationId).NotEmpty();
            RuleFor(command => command.Request.Token).NotEmpty().Length(64).Matches("^[A-Fa-f0-9]+$");
            RuleFor(command => command.Request.PublicKey).NotEmpty().MaximumLength(200);
            RuleFor(command => command.Request.Signature).NotEmpty().MaximumLength(128);
        });
    }
}
