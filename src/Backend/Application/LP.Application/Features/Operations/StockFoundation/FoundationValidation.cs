using FluentValidation;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

namespace LP.Application.Features.Operations.StockFoundation;
internal static class FoundationValidation
{
    internal static bool IsTimeZone(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        try
        {
            _ = TimeZoneInfo.FindSystemTimeZoneById(value);
            return true;
        }
        catch (Exception error)when (error is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            // Unsupported configuration input is deliberately translated to a validation result.
            return false;
        }
    }

    internal static bool Exact(decimal value)
    {
        return value >= 0 && value <= 1_000_000_000_000m && decimal.Round(value, 6) == value;
    }
}

internal sealed class ComponentValidator : AbstractValidator<FormulationComponentRequest>
{
    public ComponentValidator()
    {
        RuleFor(item => item.IngredientId).NotEmpty();
        RuleFor(item => item.Numerator).GreaterThan(0).Must(FoundationValidation.Exact);
        RuleFor(item => item.Denominator).GreaterThan(0).Must(FoundationValidation.Exact);
        RuleFor(item => item.NumeratorUnit).NotEmpty().MaximumLength(20);
        RuleFor(item => item.DenominatorUnit).NotEmpty().MaximumLength(20);
    }
}

internal sealed class StockLineValidator : AbstractValidator<StockInputLine>
{
    public StockLineValidator()
    {
        RuleFor(item => item.BatchId).NotEmpty();
        RuleFor(item => item.Quantity).InclusiveBetween(0, 1_000_000_000);
        RuleFor(item => item.BaseUnitCost).Must(FoundationValidation.Exact).WithMessage("Use a nonnegative cost with up to six decimal places.");
    }
}

internal sealed class TransferLineValidator : AbstractValidator<TransferQuantityLine>
{
    public TransferLineValidator()
    {
        RuleFor(item => item.BatchId).NotEmpty();
        RuleFor(item => item.Quantity).InclusiveBetween(1, 1_000_000_000);
    }
}
