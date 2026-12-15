using FluentValidation;

namespace LP.Application.Features.Accounting.Payables;

public sealed class DiscardSupplierDocumentValidator : AbstractValidator<DiscardSupplierDocumentCommand>
{
    public DiscardSupplierDocumentValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}
