using FluentValidation;

namespace LP.Application.Features.Accounting.Payables;

public sealed class PostSupplierPaymentValidator : AbstractValidator<PostSupplierPaymentCommand>
{
    public PostSupplierPaymentValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}
