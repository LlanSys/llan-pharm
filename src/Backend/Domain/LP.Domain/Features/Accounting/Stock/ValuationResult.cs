namespace LP.Domain.Features.Accounting.Stock;

public readonly record struct ValuationResult(ValuationState State, decimal Amount, string? Error)
{
    public static ValuationResult Moved(ValuationState state, decimal amount)
    {
        return new ValuationResult(state, amount, null);
    }

    public static ValuationResult Refused(ValuationState state, string error)
    {
        return new ValuationResult(state, 0m, error);
    }
}
