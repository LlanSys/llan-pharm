using FluentValidation;

namespace LP.Application.Features.Accounting.Payables;

public sealed class DiscardSupplierPaymentValidator : AbstractValidator<DiscardSupplierPaymentCommand>
{
    public DiscardSupplierPaymentValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}
