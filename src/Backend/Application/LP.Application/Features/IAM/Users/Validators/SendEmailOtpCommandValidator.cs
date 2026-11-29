using LP.Application.Features.IAM.Users.Commands;
using LP.SharedKernel.Validation.Features.IAM.Users.Validators;
using FluentValidation;

namespace LP.Application.Features.IAM.Users.Validators;

public sealed class SendEmailOtpCommandValidator : AbstractValidator<SendEmailOtpCommand>
{
    public SendEmailOtpCommandValidator()
    {
        RuleFor(command => command.Request)
            .NotNull()
            .SetValidator(new SendEmailOtpRequestValidator());
    }
}
