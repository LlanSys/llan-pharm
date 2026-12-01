using FluentValidation;

namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed class MergePatientsValidator : AbstractValidator<MergePatientsCommand>
{
    public MergePatientsValidator()
    {

        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Request.OperationId).NotEmpty();
            RuleFor(x => x.Request.SourceId).NotEmpty().NotEqual(x => x.Request.TargetId);
            RuleFor(x => x.Request.TargetId).NotEmpty();
            RuleFor(x => x.Request.Reason).NotEmpty().MaximumLength(500);
        });
    }
}
