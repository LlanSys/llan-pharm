using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;

public sealed class DispatchStockTransferValidator : AbstractValidator<DispatchStockTransferCommand>
{
    public DispatchStockTransferValidator()
    {
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Id).NotEmpty();
            RuleFor(x => x.Request.OperationId).NotEmpty();
            RuleFor(x => x.Request.Lines).NotNull().Must(lines => lines is { Count: > 0 and <= 100 });
            RuleForEach(x => x.Request.Lines).NotNull().SetValidator(new TransferLineValidator());
        });
    }
}
