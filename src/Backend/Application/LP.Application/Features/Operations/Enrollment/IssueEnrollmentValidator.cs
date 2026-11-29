using FluentValidation;
namespace LP.Application.Features.Operations.Enrollment;

public sealed class IssueEnrollmentValidator : AbstractValidator<IssueEnrollmentCommand>
{
    public IssueEnrollmentValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.BranchId).NotEmpty();
            RuleFor(command => command.Request.Name).NotEmpty().MaximumLength(80);
        });
    }
}
