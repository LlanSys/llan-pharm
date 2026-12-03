using FluentValidation;

namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed class RecordPrescriptionSafetyValidator : AbstractValidator<RecordPrescriptionSafetyCommand>
{
    public RecordPrescriptionSafetyValidator()
    {
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.IntakeId).NotEmpty();
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Request.OperationId).NotEmpty();
            RuleFor(x => x.Request.ExpectedRevision).InclusiveBetween(0, int.MaxValue - 1);
            RuleFor(x => x.Request.PatientConcern).MaximumLength(500);
            RuleFor(x => x.Request.AllergyStatus)
                .Must(x => x is "Unknown" or "NoKnownAllergies" or "Reported")
                .WithMessage("Select an allergy history status.");

            RuleFor(x => x.Request.Allergies).NotNull().Must(items => items is { Count: <= 10 })
                .WithMessage("Record up to ten reported allergies.");

            RuleFor(x => x.Request.AllergySource).MaximumLength(200);
            When(x => x.Request.AllergyStatus is "NoKnownAllergies" or "Reported", () =>
                RuleFor(x => x.Request.AllergySource).NotEmpty());

            RuleFor(x => x.Request).Must(x =>
                    x.Allergies is not null && (x.AllergyStatus == "Reported" ? x.Allergies.Count > 0 : x.Allergies.Count == 0))
                .WithMessage("Reported allergies require at least one substance. Other statuses require an empty list.");

            RuleForEach(x => x.Request.Allergies).NotNull().ChildRules(items =>
            {
                items.RuleFor(x => x.Substance).NotEmpty().MaximumLength(100);
                items.RuleFor(x => x.Reaction).MaximumLength(200);
            });

            When(x => x.Request.Interaction is not null, () =>
            {
                RuleFor(x => x.Request.Interaction!.Scope).NotEmpty().MaximumLength(500);
                RuleFor(x => x.Request.Interaction!.Source).NotEmpty().MaximumLength(240);
                RuleFor(x => x.Request.Interaction!.Release).NotEmpty().MaximumLength(120);
                RuleFor(x => x.Request.Interaction!.CheckedAt).NotEmpty()
                    .Must(time => time.Offset == TimeSpan.Zero);

                RuleFor(x => x.Request.Interaction!.SourceValidUntil)
                    .Must((command, until) => until is null
                        || (until.Value.Offset == TimeSpan.Zero && until >= command.Request.Interaction!.CheckedAt))
                    .WithMessage("Enter a source validity end in UTC at or after the check time.");
            });

            When(x => x.Request.Diagnosis is not null, () =>
            {
                RuleFor(x => x.Request.Diagnosis!.Key).NotEmpty().MaximumLength(120);
                RuleFor(x => x.Request.Diagnosis!.Certainty).Must(x => x is "Confirmed" or "Suspected")
                    .WithMessage("Select the certainty recorded by the prescriber.");

                RuleFor(x => x.Request.Diagnosis!.PrescriberEvidenceReference).NotEmpty().MaximumLength(200);
            });
        });
    }
}
