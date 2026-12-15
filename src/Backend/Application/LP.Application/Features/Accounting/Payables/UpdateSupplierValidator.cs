using FluentValidation;
using LP.Domain.Features.Accounting.Payables;

namespace LP.Application.Features.Accounting.Payables;

public sealed class UpdateSupplierValidator : AbstractValidator<UpdateSupplierCommand>
{
    public UpdateSupplierValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.Name).NotEmpty().MaximumLength(160);
            RuleFor(command => command.Request.KraPin).Must(pin => string.IsNullOrWhiteSpace(pin) || PayablesRules.IsKraPin(pin.Trim()))
                .WithMessage("A KRA PIN is a letter, nine digits and a letter, for example P051234567X.");
            RuleFor(command => command.Request.PaymentTermsDays).InclusiveBetween(0, PayablesRules.MaxTermsDays);
        });
    }
}
