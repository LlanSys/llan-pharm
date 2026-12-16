using FluentValidation;
using LP.Application.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Receivables.Enums;

namespace LP.Application.Features.Accounting.Receivables;

public sealed class CreateCustomerReceiptValidator : AbstractValidator<CreateCustomerReceiptCommand>
{
    public CreateCustomerReceiptValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.BookId).NotEmpty();
            RuleFor(command => command.Request.CustomerId).NotEmpty();
            RuleFor(command => command.Request.Kind).Must(ReceivablesValidation.IsReceiptKind).WithMessage("Choose a receipt, deposit or refund.");
            RuleFor(command => command.Request.MoneyAccountId).NotEmpty();
            RuleFor(command => command.Request.ReceiptDate).Must(LedgerValidation.IsLedgerDate);
            RuleFor(command => command.Request.Reference).NotEmpty().MaximumLength(60);
            RuleFor(command => command.Request.Amount).Must(amount => amount > 0 && LedgerAmounts.IsValid(amount))
                .WithMessage("Enter a positive amount with at most two decimals.");

            RuleFor(command => command.Request.RefundOfId)
                .Must((command, id) => id.HasValue == string.Equals(command.Request.Kind, nameof(CustomerReceiptKind.Refund), StringComparison.Ordinal))
                .WithMessage("A refund, and only a refund, names the receipt or deposit it gives back.");

            RuleFor(command => command.Request.Allocations).NotNull().Must(lines => lines is { Count: <= 100 })
                .WithMessage("Allocate to at most 100 invoices.");

            RuleFor(command => command.Request.Allocations)
                .Must((command, lines) => lines is null or { Count: 0 }
                    || string.Equals(command.Request.Kind, nameof(CustomerReceiptKind.Receipt), StringComparison.Ordinal))
                .WithMessage("Only a receipt is allocated when it posts. Use a deposit against invoices afterwards.");

            RuleFor(command => command.Request.Allocations)
                .Must(lines => lines is null || lines.Select(line => line.InvoiceId).Distinct().Count() == lines.Count)
                .WithMessage("Allocate to each invoice once.");

            RuleForEach(command => command.Request.Allocations).ChildRules(line =>
            {
                line.RuleFor(item => item.InvoiceId).NotEmpty();
                line.RuleFor(item => item.Amount).Must(amount => amount > 0 && LedgerAmounts.IsValid(amount))
                    .WithMessage("Each allocation is a positive amount with at most two decimals.");
            });

            RuleFor(command => command.Request)
                .Must(request => request.Allocations is null || request.Allocations.Sum(line => line.Amount) <= request.Amount)
                .WithMessage("The allocations cannot add up to more than the receipt.");
        });
    }
}
