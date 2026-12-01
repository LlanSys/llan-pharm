using FluentValidation;
namespace LP.Application.Features.Operations.ProfessionalAccess;

public sealed class RecordBranchPermitValidator : AbstractValidator<RecordBranchPermitCommand>
{
    public RecordBranchPermitValidator()
    {
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () => { RuleFor(x => x.Request.OperationId).NotEmpty(); RuleFor(x => x.Request.BranchId).NotEmpty(); RuleFor(x => x.Request.Premises).NotEmpty().MaximumLength(100); RuleFor(x => x.Request.Licence).NotEmpty().MaximumLength(150); RuleFor(x => x.Request.Category).NotEmpty().MaximumLength(200); RuleFor(x => x.Request.ValidFrom).Must(x => x.Offset == TimeSpan.Zero); RuleFor(x => x.Request.ValidUntil).Must(x => x.Offset == TimeSpan.Zero); RuleFor(x => x.Request).Must(x => x.ValidFrom < x.ValidUntil).WithMessage("Validity must have a positive duration."); RuleFor(x => x.Request.Evidence).NotEmpty().MaximumLength(1000); });
    }
}
