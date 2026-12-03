namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

public static class StocktakeReasonCodes
{
    public static IReadOnlyList<string> All
    {
        get;
    } = Array.AsReadOnly<string>([
        "PriorCountError", "UnrecordedMovement", "Damage", "Unexplained"
    ]);
}
