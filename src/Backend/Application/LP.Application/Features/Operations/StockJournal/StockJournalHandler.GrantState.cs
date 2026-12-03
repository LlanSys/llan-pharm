using LP.Domain.Features.Operations.StockAuthority.Entities;
using LP.SharedKernel.Features.Operations.StockJournal.Dtos;
namespace LP.Application.Features.Operations.StockJournal;

internal sealed partial class StockJournalHandler
{
    private async Task<IReadOnlyList<JournalGrantState>?> GrantStates(StockAuthorityWindow window, DateTimeOffset now, CancellationToken ct)
    {
        var grants = await unit.StockAllocations.ListAsync(q => q.Where(x => x.WindowId == window.Id).OrderBy(x => x.Id).Take(5001), ct).ConfigureAwait(false);

        if (grants.Count > 5000)
        {
            return null;
        }

        var batchIds = grants.Select(x => x.BatchId).Distinct().ToArray();
        var batches = await unit.StockBatches.ListAsync(q => q.Where(x => batchIds.Contains(x.Id)), ct).ConfigureAwait(false);
        var productIds = batches.Select(x => x.ProductId).Distinct().ToArray();
        var products = await unit.CatalogProducts.ListAsync(q => q.Where(x => productIds.Contains(x.Id) && x.ApprovedAt.HasValue && x.RetiredAt == null).Select(x => x.Id), ct).ConfigureAwait(false);
        var approved = products.ToHashSet();
        var locationIds = grants.Select(x => x.LocationId).Distinct().ToArray();
        var locations = await unit.StockLocations.ListAsync(q => q.Where(x => locationIds.Contains(x.Id) && x.BranchId == window.BranchId && x.LegalOwnerId == window.LegalOwnerId && x.Kind == "Available").Select(x => x.Id), ct).ConfigureAwait(false);
        var available = locations.ToHashSet();
        var branch = await unit.Branches.FirstOrDefaultAsync(x => x.Id == window.BranchId, ct).ConfigureAwait(false);
        var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, TimeZoneInfo.FindSystemTimeZoneById(branch!.TimeZoneId)).DateTime);
        var eligible = batches.Where(x => x.IsEligible(date) && approved.Contains(x.ProductId)).Select(x => x.Id).ToHashSet();
        var recalls = batches.Where(x => x.RecalledAt.HasValue).ToDictionary(x => x.Id, x => x.RecalledAt);
        return grants.Select(x => new JournalGrantState(x.Id, window.SettlementId.HasValue ? "Settled" : x.RevokedAt.HasValue ? "RevokedHeld"
            : now >= x.ExpiresAt ? "ExpiredHeld" : !available.Contains(x.LocationId) || !eligible.Contains(x.BatchId) ? "RestrictedHeld" : "Issued", recalls.GetValueOrDefault(x.BatchId))).ToArray();
    }
}
