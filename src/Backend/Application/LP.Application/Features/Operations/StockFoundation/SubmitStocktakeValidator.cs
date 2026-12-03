using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;

public sealed class SubmitStocktakeValidator : AbstractValidator<SubmitStocktakeCommand>
{
    public SubmitStocktakeValidator()
    {
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Id).NotEmpty();
            RuleFor(x => x.Request.OperationId).NotEmpty();
            RuleFor(x => x.Request.CheckpointId).NotEmpty();
            RuleFor(x => x.Request.Lines).NotNull().Must(lines => lines is { Count: > 0 and <= 100 });
            RuleForEach(x => x.Request.Lines).NotNull().ChildRules(line =>
            {
                line.RuleFor(x => x.BatchId).NotEmpty();
                line.RuleFor(x => x.Quantity).GreaterThanOrEqualTo(0);
            });
        });
    }
}
