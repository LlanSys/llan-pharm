using LP.Domain.Features.Operations.Contracts;
using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.Domain.Shared.Contracts.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using MediatR;
using System.Text.Json;

namespace LP.Application.Features.Operations.StockFoundation;

internal sealed partial class StockFoundationHandler(
    IOperationsUnitOfWork unit,
    ICurrentTenantProvider tenant,
    ICurrentActorProvider actor,
    TimeProvider clock) :
    IRequestHandler<CreateLegalOwnerCommand, AppResponse<Guid>>,
    IRequestHandler<BindBranchOwnerCommand, AppResponse<Guid>>,
    IRequestHandler<CreateIngredientCommand, AppResponse<Guid>>,
    IRequestHandler<CreateFormulationCommand, AppResponse<Guid>>,
    IRequestHandler<VerifyFormulationCommand, AppResponse<Guid>>,
    IRequestHandler<CreateProductCommand, AppResponse<Guid>>,
    IRequestHandler<ApproveProductCommand, AppResponse<Guid>>,
    IRequestHandler<ProposeCatalogProductChangeCommand, AppResponse<Guid>>,
    IRequestHandler<ReviewCatalogProductChangeCommand, AppResponse<Guid>>,
    IRequestHandler<GetCatalogProductChangesQuery, AppResponse<PageResponse<CatalogProductChangeResponse>>>,
    IRequestHandler<CreatePackCommand, AppResponse<Guid>>,
    IRequestHandler<ProposeProductPackChangeCommand, AppResponse<Guid>>,
    IRequestHandler<ReviewProductPackChangeCommand, AppResponse<Guid>>,
    IRequestHandler<GetProductPackChangesQuery, AppResponse<PageResponse<ProductPackChangeResponse>>>,
    IRequestHandler<CreateLocationCommand, AppResponse<Guid>>,
    IRequestHandler<CreateBatchCommand, AppResponse<Guid>>,
    IRequestHandler<RestrictBatchCommand, AppResponse<Guid>>,
    IRequestHandler<RecallBatchCommand, AppResponse<Guid>>,
    IRequestHandler<CreateStockDocumentCommand, AppResponse<Guid>>,
    IRequestHandler<PostStockDocumentCommand, AppResponse<Guid>>,
    IRequestHandler<CreateStockTransferCommand, AppResponse<Guid>>,
    IRequestHandler<ApproveStockTransferCommand, AppResponse<Guid>>,
    IRequestHandler<ReceiveStockTransferCommand, AppResponse<Guid>>,
    IRequestHandler<IssueStockTransferCommand, AppResponse<Guid>>,
    IRequestHandler<PreviewOpeningImportCommand, AppResponse<Guid>>,
    IRequestHandler<RejectStockWorkCommand, AppResponse<Guid>>,
    IRequestHandler<FindPackQuery, AppResponse<PackResponse>>,
    IRequestHandler<GetLegalOwnersQuery, AppResponse<PageResponse<LegalOwnerResponse>>>,
    IRequestHandler<GetOwnedBranchesQuery, AppResponse<PageResponse<OwnedBranchResponse>>>,
    IRequestHandler<GetIngredientsQuery, AppResponse<PageResponse<IngredientResponse>>>,
    IRequestHandler<GetFormulationsQuery, AppResponse<PageResponse<FormulationResponse>>>,
    IRequestHandler<GetProductsQuery, AppResponse<PageResponse<ProductResponse>>>,
    IRequestHandler<GetPacksQuery, AppResponse<PageResponse<PackResponse>>>,
    IRequestHandler<GetLocationsQuery, AppResponse<PageResponse<LocationResponse>>>,
    IRequestHandler<GetBatchesQuery, AppResponse<PageResponse<BatchResponse>>>,
    IRequestHandler<GetStockDocumentsQuery, AppResponse<PageResponse<StockDocumentResponse>>>,
    IRequestHandler<GetStockTransfersQuery, AppResponse<PageResponse<StockTransferResponse>>>,
    IRequestHandler<GetStockBalancesQuery, AppResponse<PageResponse<BalanceResponse>>>,
    IRequestHandler<GetStockMovementsQuery, AppResponse<PageResponse<MovementResponse>>>,
    IRequestHandler<StartStocktakeCommand, AppResponse<Guid>>,
    IRequestHandler<RefreshStocktakeCheckpointCommand, AppResponse<Guid>>,
    IRequestHandler<SubmitStocktakeCommand, AppResponse<Guid>>,
    IRequestHandler<ReviewStocktakeCommand, AppResponse<Guid>>,
    IRequestHandler<GetStocktakesQuery, AppResponse<PageResponse<StocktakeSummary>>>,
    IRequestHandler<GetStocktakeQuery, AppResponse<StocktakeResponse>>,
    IRequestHandler<DispatchStockTransferCommand, AppResponse<Guid>>,
    IRequestHandler<ReportTransferDiscrepancyCommand, AppResponse<Guid>>,
    IRequestHandler<ReviewTransferDiscrepancyCommand, AppResponse<Guid>>,
    IRequestHandler<GetTransferDiscrepanciesQuery, AppResponse<PageResponse<TransferDiscrepancyResponse>>>,
    IRequestHandler<GetReorderProposalQuery, AppResponse<ReorderProposalResponse>>
{
    private string Actor => actor.ActorId;
    private DateTimeOffset Now => clock.GetUtcNow();

    private static string Canonical<T>(T request)
    {
        return JsonSerializer.Serialize(request);
    }

    private static AppResponse<Guid> Fail(string message)
    {
        return AppResponses.Failure<Guid>(message);
    }

    private Task<AppResponse<Guid>> WriteAsync(Func<Task<AppResponse<Guid>>> operation, CancellationToken ct)
    {
        return unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockTenantAsync(ct).ConfigureAwait(false);
            return await operation().ConfigureAwait(false);
        }, ct);
    }

    private async Task<AppResponse<Guid>> SaveAsync(Guid id, CancellationToken ct)
    {
        await unit.CompleteAsync(ct).ConfigureAwait(false);
        return AppResponses.Success(id);
    }

    private async Task<bool> AuthorityOperationTakenAsync(Guid id, CancellationToken ct)
    {
        return await unit.OfflineStaffAssignments.AnyAsync(x => x.Id == id, ct).ConfigureAwait(false)
            || await unit.OfflineStaffAuthorities.AnyAsync(x => x.Id == id, ct).ConfigureAwait(false)
            || await unit.StockConsumptionEntries.AnyAsync(x => x.Id == id, ct).ConfigureAwait(false)
            || await unit.StockWindowSettlements.AnyAsync(x => x.Id == id, ct).ConfigureAwait(false)
            || await unit.AuthorityWindows.AnyAsync(x => x.Id == id, ct).ConfigureAwait(false)
            || await unit.StockAllocations.AnyAsync(x => x.Id == id, ct).ConfigureAwait(false)
            || await unit.StockBudgetReturns.AnyAsync(x => x.Id == id, ct).ConfigureAwait(false);
    }

    private static PageResponse<T> Page<T>(IReadOnlyList<T> rows)
    {
        return new PageResponse<T>(rows.Take(50).ToArray(), rows.Count > 50);
    }

    private async Task<StockLocation?> ActiveLocationAsync(Guid id, CancellationToken ct)
    {
        var location = await unit.StockLocations.FirstOrDefaultAsync(item => item.Id == id, ct).ConfigureAwait(false);

        if (location is null)
        {
            return null;
        }

        return await unit.Branches.AnyAsync(item => item.Id == location.BranchId && item.IsActive && item.LegalOwnerId == location.LegalOwnerId, ct).ConfigureAwait(false) ? location : null;
    }

    private async Task<DateOnly> BusinessDateAsync(StockLocation location, DateTimeOffset instant, CancellationToken ct)
    {
        var zone = await unit.Branches.FirstOrDefaultAsync(query => query.Where(item => item.Id == location.BranchId).Select(item => item.TimeZoneId), ct).ConfigureAwait(false);
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, TimeZoneInfo.FindSystemTimeZoneById(zone!)).DateTime);
    }

    private async Task<(Dictionary<(Guid, Guid), StockBalance> Balances, bool Consistent)> PositionsAsync(Guid[] locations, Guid[] batches, CancellationToken ct)
    {
        var rows = await unit.StockBalances.ListAsync(query => query.Where(item => locations.Contains(item.LocationId) && batches.Contains(item.BatchId)), ct).ConfigureAwait(false);
        var balances = rows.ToDictionary(item => (item.LocationId, item.BatchId));
        var ledger = await unit.StockMovements.ListAsync(query => query.Where(item => locations.Contains(item.LocationId) && batches.Contains(item.BatchId)).GroupBy(item => new { item.LocationId, item.BatchId }).Select(group => new { group.Key.LocationId, group.Key.BatchId, Quantity = group.Sum(item => item.Delta) }), ct).ConfigureAwait(false);
        var sums = ledger.ToDictionary(item => (item.LocationId, item.BatchId), item => item.Quantity);
        var consistent = sums.All(item => item.Value == (balances.GetValueOrDefault(item.Key)?.Quantity ?? 0)) && balances.All(item => item.Value.Quantity == sums.GetValueOrDefault(item.Key));
        return (balances, consistent);
    }

    private async Task<bool> ProductsApprovedAsync(IReadOnlyList<StockBatch> batches, CancellationToken ct)
    {
        var ids = batches.Select(item => item.ProductId).Distinct().ToArray();
        var approved = await unit.CatalogProducts.ListAsync(query => query.Where(item => ids.Contains(item.Id) && item.ApprovedAt.HasValue && item.RetiredAt == null).Select(item => item.Id), ct).ConfigureAwait(false);
        return approved.Count == ids.Length;
    }

    private async Task ApplyAsync(Dictionary<(Guid, Guid), StockBalance> positions, Guid locationId, Guid batchId, long delta, CancellationToken ct)
    {
        if (positions.TryGetValue((locationId, batchId), out var balance))
        {
            if (!balance.Apply(delta))
            {
                throw new InvalidOperationException("A prevalidated stock position changed within its transaction.");
            }

            await unit.StockBalances.UpdateAsync(balance, ct).ConfigureAwait(false);
        }
        else
        {
            balance = new StockBalance(locationId, batchId, Actor)
            {
                TenantId = tenant.TenantId
            };

            if (!balance.Apply(delta))
            {
                throw new InvalidOperationException("Invalid new stock position.");
            }

            await unit.StockBalances.CreateAsync(balance, ct).ConfigureAwait(false);
            positions.Add((locationId, batchId), balance);
        }
    }

    private async Task<AppResponse<Guid>?> ReplayAsync(Guid operationId, string kind, Guid sourceId, string canonical, CancellationToken ct)
    {
        var prior = await unit.InventoryEvents.FirstOrDefaultAsync(item => item.Id == operationId, ct).ConfigureAwait(false);

        if (prior is null)
        {
            return null;
        }

        return prior.Kind == kind && prior.SourceId == sourceId && prior.Canonical == canonical ? AppResponses.Success(sourceId) : Fail("This operation identifier already belongs to different work.");
    }
}
