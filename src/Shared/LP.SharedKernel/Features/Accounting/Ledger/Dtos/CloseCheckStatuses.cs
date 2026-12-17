namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

public static class CloseCheckStatuses
{
    public const string Passed = "Passed";

    /// <summary>Stops the close unless it is overridden.</summary>
    public const string Failed = "Failed";

    /// <summary>Worth a look, but never stops the close.</summary>
    public const string Advice = "Advice";
}
