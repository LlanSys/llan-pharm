using FluentValidation;
using LP.Application.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger;

namespace LP.Application.Features.Accounting.Payables;

public sealed class CreateSupplierInvoiceValidator : AbstractValidator<CreateSupplierInvoiceCommand>
{
    public CreateSupplierInvoiceValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.BookId).NotEmpty();
            RuleFor(command => command.Request.SupplierId).NotEmpty();
            RuleFor(command => command.Request.InvoiceDate).Must(LedgerValidation.IsLedgerDate);
            RuleFor(command => command.Request.DueDate).Must((command, due) => due is null || (LedgerValidation.IsLedgerDate(due.Value)
                && due.Value >= command.Request.InvoiceDate)).WithMessage("The due date cannot be before the invoice date.");
            RuleFor(command => command.Request.SupplierReference).NotEmpty().MaximumLength(60);
            RuleFor(command => command.Request.EtimsInvoiceNumber).MaximumLength(60);
            RuleFor(command => command.Request.Narration).NotEmpty().MaximumLength(500);
            RuleFor(command => command.Request.Lines).NotNull().Must(lines => lines is { Count: > 0 and <= 100 })
                .WithMessage("Enter between one and 100 lines.");
            RuleForEach(command => command.Request.Lines).ChildRules(line =>
            {
                line.RuleFor(item => item.AccountId).NotEmpty();
                line.RuleFor(item => item.TaxCodeId).NotEmpty().WithMessage("Choose a tax code on every line.");
                line.RuleFor(item => item.Description).NotEmpty().MaximumLength(240);
                line.RuleFor(item => item.NetAmount).Must(amount => amount > 0 && LedgerAmounts.IsValid(amount))
                    .WithMessage("Enter a positive net amount with at most two decimals.");
            });
        });
    }
}
