using FluentValidation;

namespace LP.Application.Features.Accounting.Tax;

public sealed class UpdateTaxCodeValidator : AbstractValidator<UpdateTaxCodeCommand>
{
    public UpdateTaxCodeValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.Name).NotEmpty().MaximumLength(160);
            RuleFor(command => command.Request.KraTaxType).Must(TaxRules.IsKraTaxType).WithMessage("The KRA tax type is one to four letters or digits.");
        });
    }
}
