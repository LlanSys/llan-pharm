using FluentValidation;
namespace LP.Application.Features.Operations.ProfessionalAccess;

public sealed class AssignBranchDutyValidator : AbstractValidator<AssignBranchDutyCommand>
{
    public AssignBranchDutyValidator()
    {
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () => { RuleFor(x => x.Request.OperationId).NotEmpty(); RuleFor(x => x.Request.ActorId).NotEmpty().MaximumLength(100); RuleFor(x => x.Request.Duty).Must(x => x is "BranchManager" or "Professional" or "Cashier" or "Storekeeper" or "Finance"); RuleFor(x => x.Request.Reason).NotEmpty().MaximumLength(1000); RuleFor(x => x.Request.BranchId).NotEmpty(); RuleFor(x => x.Request.ValidUntil).Must(x => x.Offset == TimeSpan.Zero); });
    }
}
