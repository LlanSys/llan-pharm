using FluentValidation;

namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed class SearchDiagnosisCatalogValidator : AbstractValidator<SearchDiagnosisCatalogQuery>
{
    public SearchDiagnosisCatalogValidator()
    {
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.IntakeId).NotEmpty();
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Request.System).Must(x => x is "ICD-10" or "ICD-11");
            RuleFor(x => x.Request.Query).NotEmpty().MaximumLength(120)
                .Must(x => x?.Trim().Length >= 2).WithMessage("Enter at least two characters.");
        });
    }
}
