using FluentValidation;
using LP.Application.Features.Accounting.Ledger;
using LP.SharedKernel.Features.Accounting.Stock.Dtos;

namespace LP.Application.Features.Accounting.Stock;

public sealed class SupplyStockCostValidator : AbstractValidator<SupplyStockCostCommand>
{
    public SupplyStockCostValidator()
    {
        RuleFor(command => command.ItemId).NotEmpty();
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.ProductId).NotEmpty();
            RuleFor(command => command.Request.UnitCost).InclusiveBetween(0m, LP.Domain.Features.Accounting.Stock.ValuationState.MaximumUnitCost)
                .Must(cost => decimal.Round(cost, LP.Domain.Features.Accounting.Stock.ValuationState.CostDecimals) == cost)
                .WithMessage("Enter a unit cost of zero or more with at most six decimals.");
        });
    }
}
