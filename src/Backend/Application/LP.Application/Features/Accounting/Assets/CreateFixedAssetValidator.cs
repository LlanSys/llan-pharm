using FluentValidation;
using LP.Application.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Assets;
using LP.Domain.Features.Accounting.Ledger;

namespace LP.Application.Features.Accounting.Assets;

public sealed class CreateFixedAssetValidator : AbstractValidator<CreateFixedAssetCommand>
{
    public CreateFixedAssetValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.BookId).NotEmpty();
            RuleFor(command => command.Request.CategoryId).NotEmpty();
            RuleFor(command => command.Request.BranchId).NotEmpty();
            RuleFor(command => command.Request.Code).NotEmpty().MaximumLength(30).Matches("^[A-Za-z0-9][A-Za-z0-9-]*$")
                .WithMessage("Use letters, digits and hyphens for the asset code.");

            RuleFor(command => command.Request.Name).NotEmpty().MaximumLength(200);
            RuleFor(command => command.Request.SerialNumber).MaximumLength(100);
            RuleFor(command => command.Request.Reference).MaximumLength(100);
            RuleFor(command => command.Request.AcquisitionDate).Must(LedgerValidation.IsLedgerDate);
            RuleFor(command => command.Request.InServiceDate).Must(LedgerValidation.IsLedgerDate);
            RuleFor(command => command.Request.OpeningThrough).Must(date => date is null || LedgerValidation.IsLedgerDate(date.Value));
            RuleFor(command => command.Request.Cost).Must(LedgerAmounts.IsValid).WithMessage("Enter a cost with at most two decimals.");
            RuleFor(command => command.Request.ResidualValue).Must(LedgerAmounts.IsValid)
                .WithMessage("Enter a residual value of zero or more with at most two decimals.");

            RuleFor(command => command.Request.OpeningDepreciation).Must(LedgerAmounts.IsValid)
                .WithMessage("Enter depreciation brought forward of zero or more with at most two decimals.");

            RuleFor(command => command.Request.UsefulLifeMonths).InclusiveBetween(1, StraightLine.MaxLifeMonths);
        });
    }
}
