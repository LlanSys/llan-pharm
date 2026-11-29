using LP.SharedKernel.Features.IAM.Users.Dtos;
using LP.SharedKernel.Validation.Validators.Common;
using FluentValidation;

namespace LP.SharedKernel.Validation.Features.IAM.Users.Validators;

public sealed class UpdateRoleRequestValidator : Validator<UpdateRoleRequest>
{
    public UpdateRoleRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().MaximumLength(80);
    }
}
