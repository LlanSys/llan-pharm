using LP.SharedKernel.Features.IAM.Users.Dtos;
using LP.Domain.Features.IAM.Users.Enums;
using LP.SharedKernel.Validation.Validators.Common;
using FluentValidation;
using System;

namespace LP.SharedKernel.Validation.Features.IAM.Users.Validators;

public sealed class SendEmailOtpRequestValidator : Validator<SendEmailOtpRequest>
{
    public SendEmailOtpRequestValidator()
    {
        RuleFor(request => request.UserId).NotEmpty().MaximumLength(450);
        RuleFor(request => request.Purpose)
            .NotEmpty()
            .Must(BeKnownOtpPurpose)
            .WithMessage("OTP purpose is not supported.");

        RuleFor(request => request.ChallengeToken).MaximumLength(4096);
    }

    private static bool BeKnownOtpPurpose(string purpose)
    {
        return Enum.TryParse<OtpPurpose>(purpose, ignoreCase: true, out _);
    }
}
