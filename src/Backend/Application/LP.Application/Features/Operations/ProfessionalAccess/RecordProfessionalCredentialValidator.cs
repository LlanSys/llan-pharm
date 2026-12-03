using FluentValidation;
namespace LP.Application.Features.Operations.ProfessionalAccess;

public sealed class RecordProfessionalCredentialValidator : AbstractValidator<RecordProfessionalCredentialCommand>
{
    public RecordProfessionalCredentialValidator()
    {
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () => { RuleFor(x => x.Request.OperationId).NotEmpty(); RuleFor(x => x.Request.ActorId).NotEmpty().MaximumLength(100); RuleFor(x => x.Request.Kind).Must(x => x is "Pharmacist" or "PharmaceuticalTechnologist"); RuleFor(x => x.Request.Registration).NotEmpty().MaximumLength(100); RuleFor(x => x.Request.Licence).NotEmpty().MaximumLength(150); RuleFor(x => x.Request.ValidFrom).Must(x => x.Offset == TimeSpan.Zero); RuleFor(x => x.Request.ValidUntil).Must(x => x.Offset == TimeSpan.Zero); RuleFor(x => x.Request).Must(x => x.ValidFrom < x.ValidUntil).WithMessage("Validity must have a positive duration."); RuleFor(x => x.Request.Evidence).NotEmpty().MaximumLength(1000); });
    }
}
