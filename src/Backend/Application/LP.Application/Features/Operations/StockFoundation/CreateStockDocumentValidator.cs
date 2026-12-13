using FluentValidation;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed class CreateStockDocumentValidator : AbstractValidator<CreateStockDocumentCommand>
{
    public CreateStockDocumentValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.OperationId).NotEmpty();
            RuleFor(command => command.Request.LocationId).NotEmpty();
            RuleFor(command => command.Request.Kind).Must(value => new[] { "Opening", "Receipt", "Adjustment" }.Contains(value, StringComparer.Ordinal)).WithMessage("Choose a supported kind.");
            RuleFor(command => command.Request.Reference).NotEmpty().MaximumLength(100);
            RuleFor(command => command.Request.Reason).NotEmpty().MaximumLength(240);
            RuleFor(command => command.Request.ReasonCode)
                .Must(code => code is not null && StockAdjustmentReasonCodes.All.Contains(code, StringComparer.Ordinal))
                .When(command => command.Request.Kind == "Adjustment")
                .WithMessage("Choose why the stock changed: expiry, damage, theft, found or count correction.");
            RuleFor(command => command.Request.ReasonCode).Null()
                .When(command => command.Request.Kind != "Adjustment")
                .WithMessage("Only adjustments carry a reason code.");
            RuleFor(command => command.Request.Lines).NotNull().Must(lines => lines is not null && lines.Count is> 0 and <= 100).WithMessage("Provide between 1 and 100 lines.");
            RuleForEach(command => command.Request.Lines).NotNull().SetValidator(new StockLineValidator());
        });
    }
}
