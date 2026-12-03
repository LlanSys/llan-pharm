using FluentValidation;

namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed class RecordPrescriptionReleaseDecisionValidator : AbstractValidator<RecordPrescriptionReleaseDecisionCommand>
{
    public RecordPrescriptionReleaseDecisionValidator()
    {
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.IntakeId).NotEmpty();
        RuleFor(x => x.RegimenRevisionId).NotEmpty();
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Request.OperationId).NotEmpty();
            RuleFor(x => x.Request.ExpectedSequence).InclusiveBetween(0, int.MaxValue - 1);
            RuleFor(x => x.Request.Outcome).Must(x => x is "Authorize" or "Hold");
            RuleFor(x => x.Request.Rationale).NotEmpty().MaximumLength(500);
            RuleFor(x => x.Request.SafetyAssessment).MaximumLength(500);
            RuleFor(x => x.Request.SubstitutionConcern).MaximumLength(500);
            When(x => x.Request.Outcome == "Authorize", () =>
            {
                RuleFor(x => x.Request.Quantity).InclusiveBetween(1, 1_000_000);
                RuleFor(x => x.Request.RuleId).NotEmpty();
                RuleFor(x => x.Request.SafetyRevisionId).NotEmpty();
                RuleFor(x => x.Request.EvidenceId).NotEmpty();
                RuleFor(x => x.Request.SafetyAssessment).NotEmpty();
                RuleFor(x => x.Request.SubstitutionConcern).Empty();
            });

            When(x => x.Request.Outcome == "Hold", () =>
            {
                RuleFor(x => x.Request.Quantity).Equal(0);
                RuleFor(x => x.Request.RuleId).Null();
                RuleFor(x => x.Request.SafetyRevisionId).Null();
                RuleFor(x => x.Request.EvidenceId).Null();
            });
        });
    }
}
