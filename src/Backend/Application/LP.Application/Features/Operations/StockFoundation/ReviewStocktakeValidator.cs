using FluentValidation;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

namespace LP.Application.Features.Operations.StockFoundation;

public sealed class ReviewStocktakeValidator : AbstractValidator<ReviewStocktakeCommand>
{
    public ReviewStocktakeValidator()
    {
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Id).NotEmpty();
            RuleFor(x => x.Request.OperationId).NotEmpty();
            RuleFor(x => x.Request.Evidence).NotEmpty().MaximumLength(500);
            RuleFor(x => x.Request.Reasons).Must(reasons => reasons is null or { Count: <= 100 });
            RuleForEach(x => x.Request.Reasons).NotNull().ChildRules(reason =>
            {
                reason.RuleFor(x => x.BatchId).NotEmpty();
                reason.RuleFor(x => x.Code).Must(code => StocktakeReasonCodes.All.Contains(code, StringComparer.Ordinal));
            });
        });
    }
}
