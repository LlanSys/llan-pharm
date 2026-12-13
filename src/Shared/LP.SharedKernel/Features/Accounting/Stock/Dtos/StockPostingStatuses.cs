namespace LP.SharedKernel.Features.Accounting.Stock.Dtos;

public static class StockPostingStatuses
{
    public const string Pending = "Pending";
    public const string Posted = "Posted";
    public const string Failed = "Failed";
    public const string Ignored = "Ignored";
    public const string Open = "Open";

    /// <summary>Filters the queue screen accepts: open items (pending and failed) or one status.</summary>
    public static IReadOnlyList<string> Filters { get; } = Array.AsReadOnly([Open, Pending, Failed, Posted, Ignored]);
}
