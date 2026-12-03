using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed class RejectStockWorkValidator : AbstractValidator<RejectStockWorkCommand>
{
    public RejectStockWorkValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () => RuleFor(command => command.Request.Reason).NotEmpty().MaximumLength(240));
    }
}
