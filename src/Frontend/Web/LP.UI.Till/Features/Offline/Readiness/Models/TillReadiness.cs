namespace LP.UI.Till.Features.Offline.Readiness.Models;

internal sealed record TillReadiness(
    bool StorageAvailable,
    bool PersistentStorage,
    bool Enrolled,
    int PendingOperations,
    bool NetworkAvailable);
