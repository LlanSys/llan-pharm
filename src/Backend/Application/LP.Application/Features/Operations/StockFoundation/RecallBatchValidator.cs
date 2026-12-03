using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;

public sealed class RecallBatchValidator : AbstractValidator<RecallBatchCommand>
{
    public RecallBatchValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Request.OperationId).NotEmpty();
            RuleFor(x => x.Request.Reference).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Request.Reason).NotEmpty().MaximumLength(240);
        });
    }
}
