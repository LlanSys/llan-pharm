using LP.SharedKernel.Features.IAM.Users.Dtos;
using LP.SharedKernel.Validation.Validators.Common;
using FluentValidation;

namespace LP.SharedKernel.Validation.Features.IAM.Users.Validators;

public sealed class RefreshTokenRequestValidator : Validator<RefreshTokenRequest>
{
    public RefreshTokenRequestValidator()
    {
        RuleFor(request => request.AccessToken).NotEmpty();
        RuleFor(request => request.RefreshToken).NotEmpty();
    }
}
