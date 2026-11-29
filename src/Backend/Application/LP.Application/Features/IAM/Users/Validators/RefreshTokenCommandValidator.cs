using LP.Application.Features.IAM.Users.Commands;
using LP.SharedKernel.Validation.Features.IAM.Users.Validators;
using FluentValidation;

namespace LP.Application.Features.IAM.Users.Validators;

public sealed class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(command => command.Request)
            .NotNull()
            .SetValidator(new RefreshTokenRequestValidator());
    }
}
