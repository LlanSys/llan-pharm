namespace LP.Domain.Features.Operations.Contracts;

public static class StockOccurrenceKinds
{
    public const string OpeningStock = "OpeningStock";
    public const string StockReceipt = "StockReceipt";
    public const string StockAdjustment = "StockAdjustment";
    public const string StocktakeVariance = "StocktakeVariance";
    public const string TransferIssued = "TransferIssued";
    public const string TransferReceived = "TransferReceived";
    public const string TransferLoss = "TransferLoss";
    public const string OfflineConsumption = "OfflineConsumption";

    public static IReadOnlyList<string> All { get; } = Array.AsReadOnly([OpeningStock, StockReceipt, StockAdjustment,
        StocktakeVariance, TransferIssued, TransferReceived, TransferLoss, OfflineConsumption]);
}
