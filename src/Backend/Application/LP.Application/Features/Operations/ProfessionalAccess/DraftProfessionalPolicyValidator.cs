using FluentValidation;
namespace LP.Application.Features.Operations.ProfessionalAccess;

public sealed class DraftProfessionalPolicyValidator : AbstractValidator<DraftProfessionalPolicyCommand>
{
    public DraftProfessionalPolicyValidator()
    {
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () => { RuleFor(x => x.Request.OperationId).NotEmpty(); RuleFor(x => x.Request.BranchId).NotEmpty(); RuleFor(x => x.Request.Version).GreaterThan(0); RuleFor(x => x.Request.ResponsibleActorId).NotEmpty().MaximumLength(100); RuleFor(x => x.Request.PharmacistActions).InclusiveBetween(0, 15); RuleFor(x => x.Request.TechnologistActions).InclusiveBetween(0, 15); RuleFor(x => x.Request.Rules).NotEmpty().MaximumLength(16000); RuleFor(x => x.Request.Source).NotEmpty().MaximumLength(3000); RuleFor(x => x.Request.ValidFrom).Must(x => x.Offset == TimeSpan.Zero); RuleFor(x => x.Request.ValidUntil).Must(x => x.Offset == TimeSpan.Zero); RuleFor(x => x.Request).Must(x => x.ValidFrom < x.ValidUntil).WithMessage("Validity must have a positive duration."); });
    }
}
