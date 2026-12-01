using FluentValidation;

namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed class RecordPrescriptionSupplyRuleValidator : AbstractValidator<RecordPrescriptionSupplyRuleCommand>
{
    public RecordPrescriptionSupplyRuleValidator()
    {
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.IntakeId).NotEmpty();
        RuleFor(x => x.RegimenRevisionId).NotEmpty();
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Request.OperationId).NotEmpty();
            RuleFor(x => x.Request.PolicyId).NotEmpty();
            RuleFor(x => x.Request.ExpectedRuleId).Must(x => x != Guid.Empty);
            RuleFor(x => x.Request.Classification).Must(x => x is "Routine" or "Restricted" or "Excluded");
            RuleFor(x => x.Request.AllowPartial).Must((command, partial) => !partial || command.Request.Classification == "Routine");
            RuleFor(x => x.Request.EvidenceReference).NotEmpty().MaximumLength(200);
        });
    }
}
