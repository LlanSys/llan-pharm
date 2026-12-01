using FluentValidation;

namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed class SearchPatientsValidator : AbstractValidator<SearchPatientsQuery>
{
    public SearchPatientsValidator()
    {

        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Request.Query).NotEmpty().MaximumLength(160)
                .Must(value => value?.Trim().Length >= 2)
                .WithMessage("Enter at least two characters.");
        });
    }
}
