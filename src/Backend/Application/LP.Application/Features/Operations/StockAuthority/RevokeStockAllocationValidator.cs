using FluentValidation;
namespace LP.Application.Features.Operations.StockAuthority;

public sealed class RevokeStockAllocationValidator : AbstractValidator<RevokeStockAllocationCommand>
{
    public RevokeStockAllocationValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Request.Reason).NotEmpty().MaximumLength(1000);
    }
}
