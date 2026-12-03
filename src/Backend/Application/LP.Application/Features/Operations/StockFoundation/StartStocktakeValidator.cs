using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;

public sealed class StartStocktakeValidator : AbstractValidator<StartStocktakeCommand>
{
    public StartStocktakeValidator()
    {
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Request.OperationId).NotEmpty();
            RuleFor(x => x.Request.LocationId).NotEmpty();
            RuleFor(x => x.Request.Reference).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Request.BatchIds).NotNull().Must(ids => ids is { Count: > 0 and <= 100 }
                && ids.Distinct().Count() == ids.Count && ids.All(id => id != Guid.Empty));
        });
    }
}
