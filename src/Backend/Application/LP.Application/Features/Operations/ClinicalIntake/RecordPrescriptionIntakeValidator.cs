using FluentValidation;

namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed class RecordPrescriptionIntakeValidator : AbstractValidator<RecordPrescriptionIntakeCommand>
{
    public RecordPrescriptionIntakeValidator()
    {

        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Request.OperationId).NotEmpty();
            RuleFor(x => x.Request.PatientId).NotEmpty();
            RuleFor(x => x.Request.Source).Must(source => source is "Paper" or "Electronic")
                .WithMessage("Select a supported prescription source.");

            RuleFor(x => x.Request.Prescriber).NotEmpty().MaximumLength(160);
            RuleFor(x => x.Request.PrescriberReference).NotEmpty().MaximumLength(120);
            RuleFor(x => x.Request.IssuedOn).NotEmpty();
            RuleFor(x => x.Request.ValidThrough)
                .Must((x, date) => !date.HasValue || date.Value >= x.Request.IssuedOn)
                .WithMessage("The supplied validity date precedes the issue date.");
        });
    }
}
