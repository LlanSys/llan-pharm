using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;

public sealed class ReviewTransferDiscrepancyValidator : AbstractValidator<ReviewTransferDiscrepancyCommand>
{
    public ReviewTransferDiscrepancyValidator()
    {
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.TransferId).NotEmpty();
            RuleFor(x => x.Id).NotEmpty();
            RuleFor(x => x.Request.OperationId).NotEmpty();
            RuleFor(x => x.Request.Evidence).NotEmpty().MaximumLength(500);
        });
    }
}
