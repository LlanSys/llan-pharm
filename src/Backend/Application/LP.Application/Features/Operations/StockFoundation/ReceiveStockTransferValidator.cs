using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed class ReceiveStockTransferValidator : AbstractValidator<ReceiveStockTransferCommand>
{
    public ReceiveStockTransferValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.OperationId).NotEmpty();
            RuleFor(command => command.Request.Reference).NotEmpty().MaximumLength(100);
            RuleFor(command => command.Request.Lines).NotNull().Must(lines => lines is not null && lines.Count is> 0 and <= 100).WithMessage("Provide between 1 and 100 lines.");
            RuleForEach(command => command.Request.Lines).NotNull().SetValidator(new TransferLineValidator());
        });
    }
}
