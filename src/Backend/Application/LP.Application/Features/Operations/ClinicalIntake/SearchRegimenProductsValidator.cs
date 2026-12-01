using FluentValidation;

namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed class SearchRegimenProductsValidator : AbstractValidator<SearchRegimenProductsQuery>
{
    public SearchRegimenProductsValidator()
    {
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.IntakeId).NotEmpty();
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () => RuleFor(x => x.Request.Query).NotEmpty().MaximumLength(120)
            .Must(x => x?.Trim().Length >= 2).WithMessage("Enter at least two characters."));
    }
}
