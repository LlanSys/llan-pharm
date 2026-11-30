using FluentValidation;
namespace LP.Application.Features.Operations.StockAuthority;

public sealed class IssueStockAllocationValidator : AbstractValidator<IssueStockAllocationCommand>
{
    public IssueStockAllocationValidator()
    {
        RuleFor(x => x.Request.OperationId).NotEmpty();
        RuleFor(x => x.Request.WindowId).NotEmpty();
        RuleFor(x => x.Request.LocationId).NotEmpty();
        RuleFor(x => x.Request.BatchId).NotEmpty();
        RuleFor(x => x.Request.Quantity).InclusiveBetween(1, 1_000_000_000);
        RuleFor(x => x.Request.Reference).NotEmpty().MaximumLength(100);
    }
}
