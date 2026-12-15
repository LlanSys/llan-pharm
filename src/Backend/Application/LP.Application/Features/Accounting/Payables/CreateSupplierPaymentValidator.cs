using FluentValidation;
using LP.Application.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger;

namespace LP.Application.Features.Accounting.Payables;

public sealed class CreateSupplierPaymentValidator : AbstractValidator<CreateSupplierPaymentCommand>
{
    public CreateSupplierPaymentValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.BookId).NotEmpty();
            RuleFor(command => command.Request.SupplierId).NotEmpty();
            RuleFor(command => command.Request.PaymentAccountId).NotEmpty();
            RuleFor(command => command.Request.PaymentDate).Must(LedgerValidation.IsLedgerDate);
            RuleFor(command => command.Request.Reference).NotEmpty().MaximumLength(60);
            RuleFor(command => command.Request.Amount).Must(amount => amount > 0 && LedgerAmounts.IsValid(amount))
                .WithMessage("Enter a positive amount with at most two decimals.");
            RuleFor(command => command.Request.Allocations).NotNull().Must(lines => lines is { Count: <= 100 })
                .WithMessage("Allocate to at most 100 invoices.");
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
                .WithMessage("The allocations cannot add up to more than the payment.");
        });
    }
}
