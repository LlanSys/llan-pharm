namespace LP.SharedKernel.Features.Accounting.Stock.Dtos;

/// <summary>What one run of the stock posting queue did.</summary>
public sealed record StockPostingRunResponse(int Received, int Posted, int Ignored, int Failed, int Waiting);
