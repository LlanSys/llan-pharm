using FluentValidation;
namespace LP.Application.Features.Operations.Enrollment;

public sealed class CreateBranchValidator : AbstractValidator<CreateBranchCommand>
{
    public CreateBranchValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.Code).NotEmpty().MaximumLength(20).Matches("^[A-Za-z0-9-]+$");
            RuleFor(command => command.Request.Name).NotEmpty().MaximumLength(120);
        });
    }
}
