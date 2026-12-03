using FluentValidation;
namespace LP.Application.Features.Operations.Enrollment;

public sealed class DeactivateBranchValidator : AbstractValidator<DeactivateBranchCommand>
{
    public DeactivateBranchValidator()
    {
        RuleFor(command => command.BranchId).NotEmpty();
    }
}
