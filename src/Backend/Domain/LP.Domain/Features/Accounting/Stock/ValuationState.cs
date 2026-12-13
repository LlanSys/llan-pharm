namespace LP.Domain.Features.Accounting.Stock;

/// <summary>
/// Moving weighted average cost of one product for one legal owner (DEC 06), in base units. Values are ledger amounts
/// (two decimals); the average keeps six. Every operation returns a new state and the amount it moves, or an error,
/// and never changes the state it was called on, so a posting can be planned before anything is written.
/// </summary>
public readonly record struct ValuationState(long Quantity, decimal Value, decimal? AverageCost)
{
    public const int CostDecimals = 6;
    public const decimal MaximumUnitCost = 999_999_999_999.999999m;

    public static ValuationState Empty { get; } = new(0, 0m, null);

    /// <summary>
    /// Adds stock. With a cost the average moves; without one the stock comes in at the current average, and a product
    /// that has never had a cost is refused rather than guessed.
    /// </summary>
    public ValuationResult Add(long quantity, decimal? unitCost)
    {
        if (quantity <= 0)
        {
            return ValuationResult.Refused(this, "Only a positive quantity can be added.");
        }

        if (unitCost is < 0 or > MaximumUnitCost)
        {
            return ValuationResult.Refused(this, "The unit cost is out of range.");
        }

        var cost = unitCost ?? AverageCost;

        if (cost is null)
        {
            return ValuationResult.Refused(this, ValuationErrors.UnknownCost);
        }

        var amount = decimal.Round(quantity * cost.Value, 2, MidpointRounding.AwayFromZero);
        var next = Settle(checked(Quantity + quantity), Value + amount, AverageCost);
        return ValuationResult.Moved(next, amount);
    }

    /// <summary>Removes stock at the current average. Taking the last unit takes the whole remaining value.</summary>
    public ValuationResult Remove(long quantity)
    {
        if (quantity <= 0)
        {
            return ValuationResult.Refused(this, "Only a positive quantity can be removed.");
        }

        if (quantity > Quantity)
        {
            return ValuationResult.Refused(this, ValuationErrors.NegativeQuantity);
        }

        var amount = quantity == Quantity
            ? Value
            : Math.Min(Value, decimal.Round(quantity * AverageCost!.Value, 2, MidpointRounding.AwayFromZero));
        return ValuationResult.Moved(Settle(Quantity - quantity, Value - amount, AverageCost), amount);
    }

    /// <summary>The value the given quantity would leave at, without removing it: used for stock moving between branches.</summary>
    public ValuationResult Measure(long quantity)
    {
        var removed = Remove(quantity);
        return removed.Error is null ? ValuationResult.Moved(this, removed.Amount) : removed;
    }

    /// <summary>Removes a known quantity at a known value: stock already valued, such as goods lost in transit.</summary>
    public ValuationResult RemoveAtValue(long quantity, decimal amount)
    {
        if (quantity <= 0 || amount < 0)
        {
            return ValuationResult.Refused(this, "Only a positive quantity can be removed.");
        }

        if (quantity > Quantity || amount > Value)
        {
            return ValuationResult.Refused(this, ValuationErrors.NegativeQuantity);
        }

        return ValuationResult.Moved(Settle(Quantity - quantity, Value - amount, AverageCost), amount);
    }

    /// <summary>Lowers the value of stock on hand without changing its quantity: a write-down to net realisable value.</summary>
    public ValuationResult WriteDown(decimal amount)
    {
        if (amount <= 0 || decimal.Round(amount, 2) != amount)
        {
            return ValuationResult.Refused(this, "A write-down needs a positive amount with at most two decimals.");
        }

        if (Quantity == 0)
        {
            return ValuationResult.Refused(this, "There is no stock of this product to write down.");
        }

        if (amount > Value)
        {
            return ValuationResult.Refused(this, "A write-down cannot exceed the stock's current value.");
        }

        return ValuationResult.Moved(Settle(Quantity, Value - amount, AverageCost), amount);
    }

    /// <summary>The average follows the value per unit while stock is held and is kept when stock runs out.</summary>
    private static ValuationState Settle(long quantity, decimal value, decimal? previousAverage)
    {
        if (quantity == 0)
        {
            return new ValuationState(0, 0m, previousAverage);
        }

        return new ValuationState(quantity, value, decimal.Round(value / quantity, CostDecimals, MidpointRounding.AwayFromZero));
    }
}
