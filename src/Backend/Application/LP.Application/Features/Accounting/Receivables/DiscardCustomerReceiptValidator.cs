using FluentValidation;

namespace LP.Application.Features.Accounting.Receivables;

public sealed class DiscardCustomerReceiptValidator : AbstractValidator<DiscardCustomerReceiptCommand>
{
    public DiscardCustomerReceiptValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}
