using FluentValidation;
using LP.Application.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Assets.Enums;
using LP.Domain.Features.Accounting.Ledger;

namespace LP.Application.Features.Accounting.Assets;

public sealed class CreateAssetDisposalValidator : AbstractValidator<CreateAssetDisposalCommand>
{
    public CreateAssetDisposalValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.AssetId).NotEmpty();
            RuleFor(command => command.Request.Kind).Must(AssetValidation.IsDisposalKind).WithMessage("Choose a sale, a write-off or a correction.");
            RuleFor(command => command.Request.DisposalDate).Must(LedgerValidation.IsLedgerDate);
            RuleFor(command => command.Request.Reason).NotEmpty().MaximumLength(500);
            RuleFor(command => command.Request.Reference).MaximumLength(100);
        });

        When(command => command.Request?.Kind == nameof(AssetDisposalKind.Sale), () =>
        {
            RuleFor(command => command.Request.Proceeds).Must(amount => amount > 0m && LedgerAmounts.IsValid(amount))
                .WithMessage("Enter the sale price before VAT, with at most two decimals. Record an asset given away or scrapped as a write-off.");

            RuleFor(command => command.Request.MoneyAccountId).NotEmpty().WithMessage("Choose the account the money went into.");
        }).Otherwise(() =>
        {
            RuleFor(command => command.Request).Must(input => input is null || (input.Proceeds == 0m && input.MoneyAccountId is null && input.TaxCodeId is null))
                .WithMessage("Only a sale has a price, a money account and a tax code.");
        });
    }
}
