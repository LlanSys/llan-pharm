using LP.SharedKernel.Features.IAM.Permissions.Dtos;
using LP.SharedKernel.Validation.Validators.Common;
using FluentValidation;

namespace LP.SharedKernel.Validation.Features.IAM.Permissions.Validators;

public sealed class UpdatePermissionRequestValidator : Validator<UpdatePermissionRequest>
{
    public UpdatePermissionRequestValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Permission ID is required.");

        RuleFor(x => new CreatePermissionRequest
        {

            Context = x.Context,
            Resource = x.Resource,
            Action = x.Action,
            Description = x.Description
        }).SetValidator(new CreatePermissionRequestValidator());
    }
}
