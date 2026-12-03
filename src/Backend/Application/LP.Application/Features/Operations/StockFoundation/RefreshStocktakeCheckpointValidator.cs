using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;

public sealed class RefreshStocktakeCheckpointValidator : AbstractValidator<RefreshStocktakeCheckpointCommand>
{
    public RefreshStocktakeCheckpointValidator()
    {
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Id).NotEmpty();
            RuleFor(x => x.Request.OperationId).NotEmpty();
            RuleFor(x => x.Request.PreviousCheckpointId).NotEmpty();
        });
    }
}
