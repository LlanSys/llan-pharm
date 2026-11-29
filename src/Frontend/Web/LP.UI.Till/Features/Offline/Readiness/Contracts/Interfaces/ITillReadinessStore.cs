using LP.UI.Till.Features.Offline.Readiness.Models;

namespace LP.UI.Till.Features.Offline.Readiness.Contracts.Interfaces;

internal interface ITillReadinessStore
{
    ValueTask<TillReadiness> PairAsync(string code, CancellationToken cancellationToken = default);
    ValueTask<TillReadiness> ReadAsync(CancellationToken cancellationToken = default);

    ValueTask<TillReadiness> RequestPersistenceAsync(CancellationToken cancellationToken = default);
}
