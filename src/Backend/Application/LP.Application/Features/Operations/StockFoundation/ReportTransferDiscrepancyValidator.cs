using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;

public sealed class ReportTransferDiscrepancyValidator : AbstractValidator<ReportTransferDiscrepancyCommand>
{
    public ReportTransferDiscrepancyValidator()
    {
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Id).NotEmpty();
            RuleFor(x => x.Request.OperationId).NotEmpty();
            RuleFor(x => x.Request.BatchId).NotEmpty();
            RuleFor(x => x.Request.Quantity).InclusiveBetween(1, 1_000_000_000);
            RuleFor(x => x.Request.Reference).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Request.Reason).NotEmpty().MaximumLength(500);
        });
    }
}
