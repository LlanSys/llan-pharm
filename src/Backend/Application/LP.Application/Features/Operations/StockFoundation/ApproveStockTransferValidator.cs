using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed class ApproveStockTransferValidator : AbstractValidator<ApproveStockTransferCommand>
{
    public ApproveStockTransferValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.Evidence).NotEmpty().MaximumLength(240);
        });
    }
}
