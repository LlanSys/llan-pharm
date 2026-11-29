using FluentValidation;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed class PreviewOpeningImportValidator : AbstractValidator<PreviewOpeningImportCommand>
{
    public PreviewOpeningImportValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.OperationId).NotEmpty();
            RuleFor(command => command.Request.LocationId).NotEmpty();
            RuleFor(command => command.Request.Reference).NotEmpty().MaximumLength(100);
            RuleFor(command => command.Request.Reason).NotEmpty().MaximumLength(240);
            RuleFor(command => command.Request.Rows).NotNull().Must(rows => rows is not null && rows.Count is> 0 and <= 100).WithMessage("Import between 1 and 100 stock rows at a time.");
            RuleForEach(command => command.Request.Rows).NotNull().SetValidator(new OpeningRowValidator());
        });
    }
}

internal sealed class OpeningRowValidator : AbstractValidator<OpeningImportRow>
{
    public OpeningRowValidator()
    {
        RuleFor(row => row.Sku).NotEmpty().MaximumLength(40).Matches("^[A-Za-z0-9-]+$");
        RuleFor(row => row.Lot).NotEmpty().MaximumLength(80);
        RuleFor(row => row.ExpiryDate).GreaterThan(DateOnly.MinValue);
        RuleFor(row => row.BaseQuantity).InclusiveBetween(1, 1_000_000_000);
        RuleFor(row => row.BaseUnitCost).Must(FoundationValidation.Exact);
    }
}
