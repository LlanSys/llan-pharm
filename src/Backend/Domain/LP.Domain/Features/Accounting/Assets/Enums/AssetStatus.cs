namespace LP.Domain.Features.Accounting.Assets.Enums;

/// <summary>
/// A draft waits for a second person. An active asset depreciates. Removed means it was registered by mistake: its depreciation was
/// taken back and its cost was never taken off the ledger.
/// </summary>
public enum AssetStatus
{
    Draft = 1,
    Active = 2,
    Disposed = 3,
    Discarded = 4,
    Removed = 5
}
