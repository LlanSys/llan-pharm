using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

namespace LP.Application.Features.Operations.StockFoundation;

internal sealed partial class StockFoundationHandler
{
    public async Task<AppResponse<PackResponse>> Handle(FindPackQuery command, CancellationToken ct)
    {
        var code = command.Barcode.Trim().ToUpperInvariant();
        var root = await unit.ProductPacks.FirstOrDefaultAsync(q => q.Where(x => x.Barcode == code)
            .Select(x => (Guid?)x.Id), ct).ConfigureAwait(false);

        var pack = root is null ? null : await unit.ProductPacks.FirstOrDefaultAsync(q => q
            .Where(x => x.EndedAt == null && x.Product.ApprovedAt != null && x.Product.RetiredAt == null
                && (x.Id == root.Value || x.SeriesRootId == root.Value))
            .Select(x => new PackResponse(x.Id, x.ProductId, x.Name, x.UnitsPerPack, x.BaseUnit, code, x.Version,
                x.SeriesRootId, x.EndedAt)), ct).ConfigureAwait(false);

        return pack is null ? AppResponses.NotFound<PackResponse>("The barcode has no current pack in this chain.")
            : AppResponses.Success(pack);
    }

    public async Task<AppResponse<PageResponse<LegalOwnerResponse>>> Handle(GetLegalOwnersQuery command, CancellationToken ct)
    {
        var rows = await unit.LegalOwners.ListAsync(query => query.OrderByDescending(item => item.Id).Skip(command.Page * 50).Take(51).Select(item => new LegalOwnerResponse(item.Id, item.Code, item.Name, item.RegistrationReference, item.Currency)), ct).ConfigureAwait(false);
        return AppResponses.Success(Page(rows));
    }

    public async Task<AppResponse<PageResponse<OwnedBranchResponse>>> Handle(GetOwnedBranchesQuery command, CancellationToken ct)
    {
        var rows = await unit.Branches.ListAsync(query => query.OrderByDescending(item => item.Id).Skip(command.Page * 50).Take(51).Select(item => new OwnedBranchResponse(item.Id, item.Code, item.Name, item.LegalOwnerId, item.TimeZoneId, item.IsActive)), ct).ConfigureAwait(false);
        return AppResponses.Success(Page(rows));
    }

    public async Task<AppResponse<PageResponse<IngredientResponse>>> Handle(GetIngredientsQuery command, CancellationToken ct)
    {
        var rows = await unit.CatalogIngredients.ListAsync(query => query.OrderByDescending(item => item.Id).Skip(command.Page * 50).Take(51).Select(item => new IngredientResponse(item.Id, item.Code, item.Name)), ct).ConfigureAwait(false);
        return AppResponses.Success(Page(rows));
    }

    public async Task<AppResponse<PageResponse<FormulationResponse>>> Handle(GetFormulationsQuery command, CancellationToken ct)
    {
        var rows = await unit.CatalogFormulations.ListAsync(query => query.OrderByDescending(item => item.Id).Skip(command.Page * 50).Take(51).Select(item => new FormulationResponse(item.Id, item.Name, item.DosageForm, item.Route, item.Release, item.Source, item.SourceVersion, item.PermittedUse, item.VerifiedBy, item.Components.Select(component => new FormulationComponentRequest(component.IngredientId, component.Numerator, component.NumeratorUnit, component.Denominator, component.DenominatorUnit)).ToArray())), ct).ConfigureAwait(false);
        return AppResponses.Success(Page(rows));
    }

    public async Task<AppResponse<PageResponse<ProductResponse>>> Handle(GetProductsQuery command, CancellationToken ct)
    {
        var search = command.Search.Trim();
        var normalizedSku = search.ToUpperInvariant();
        var rows = await unit.CatalogProducts.ListAsync(query => query.Where(item => search == "" || item.Sku.Contains(normalizedSku) || item.Name.Contains(search)).OrderByDescending(item => item.Id).Skip(command.Page * 50).Take(51).Select(item => new ProductResponse(item.Id, item.Sku, item.Name, item.Category, item.BaseUnit, item.FormulationId, item.Manufacturer, item.RegistrationReference, item.WholeContainerOnly, item.Source, item.SourceVersion, item.PermittedUse, item.ApprovedBy,
            item.Version, item.RetiredAt, item.AllowsUndatedLots, item.SealedContainerUnits, item.SupplyPackUnits, item.AllowsOpenedContainerReview)), ct).ConfigureAwait(false);

        return AppResponses.Success(Page(rows));
    }

    public async Task<AppResponse<PageResponse<PackResponse>>> Handle(GetPacksQuery command, CancellationToken ct)
    {
        var rows = await unit.ProductPacks.ListAsync(q => q
            .Where(x => (command.IncludeEnded || (x.EndedAt == null && x.Product.ApprovedAt != null && x.Product.RetiredAt == null)) && (!command.ProductId.HasValue || x.ProductId == command.ProductId.Value))
            .OrderByDescending(x => x.Id).Skip(command.Page * 50).Take(51)
            .Select(x => new PackResponse(x.Id, x.ProductId, x.Name, x.UnitsPerPack, x.BaseUnit,
                x.Barcode ?? x.SeriesRoot!.Barcode, x.Version, x.SeriesRootId, x.EndedAt)), ct).ConfigureAwait(false);

        return AppResponses.Success(Page(rows));
    }

    public async Task<AppResponse<PageResponse<LocationResponse>>> Handle(GetLocationsQuery command, CancellationToken ct)
    {
        var rows = await unit.StockLocations.ListAsync(query => query.OrderByDescending(item => item.Id).Skip(command.Page * 50).Take(51).Select(item => new LocationResponse(item.Id, item.BranchId, item.LegalOwnerId, item.Code, item.Name, item.Kind)), ct).ConfigureAwait(false);
        return AppResponses.Success(Page(rows));
    }

    public async Task<AppResponse<PageResponse<BatchResponse>>> Handle(GetBatchesQuery command, CancellationToken ct)
    {
        var rows = await unit.StockBatches.ListAsync(q => q.Where(x => (!command.ProductId.HasValue || x.ProductId == command.ProductId.Value)
            && (!command.LegalOwnerId.HasValue || x.LegalOwnerId == command.LegalOwnerId.Value))
            .OrderByDescending(x => x.Id).Skip(command.Page * 50).Take(51)
            .Select(x => new BatchResponse(x.Id, x.LegalOwnerId, x.ProductId, x.Lot, x.ExpiryDate, x.IsBlocked,
                x.RestrictionReason, x.RecalledAt, x.RecallReference)), ct).ConfigureAwait(false);

        var productIds = rows.Select(x => x.ProductId).Distinct().ToArray();
        var ownerIds = rows.Select(x => x.LegalOwnerId).Distinct().ToArray();
        var products = (await unit.CatalogProducts.ListAsync(q => q.Where(x => productIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Sku, x.Name }), ct).ConfigureAwait(false)).ToDictionary(x => x.Id);

        var owners = (await unit.LegalOwners.ListAsync(q => q.Where(x => ownerIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Code }), ct).ConfigureAwait(false)).ToDictionary(x => x.Id);

        return AppResponses.Success(Page(rows.Select(x => x with
        {
            ProductSku = products.GetValueOrDefault(x.ProductId)?.Sku,
            ProductName = products.GetValueOrDefault(x.ProductId)?.Name,
            OwnerCode = owners.GetValueOrDefault(x.LegalOwnerId)?.Code
        }).ToArray()));
    }

    public async Task<AppResponse<PageResponse<StockDocumentResponse>>> Handle(GetStockDocumentsQuery command, CancellationToken ct)
    {
        var rows = await unit.StockDocuments.ListAsync(query => query.OrderByDescending(item => item.Id).Skip(command.Page * 50).Take(51).Select(item => new StockDocumentResponse(item.Id, item.LocationId, item.Kind, item.Reference, item.Reason, item.CreatedBy, item.PostedBy, item.ApprovalEvidence, item.Lines.Select(line => new StockDocumentLineResponse(line.BatchId, line.Delta, line.ExpectedQuantity, line.EnteredQuantity, line.PackFactor, line.BaseUnitCost, line.ProductSnapshot, line.BaseUnit,
            line.PackId, line.Pack == null ? null : line.Pack.Version)).ToArray(), item.CancelledAt, item.CancellationReason)), ct).ConfigureAwait(false);

        return AppResponses.Success(Page(rows));
    }

    public async Task<AppResponse<PageResponse<StockTransferResponse>>> Handle(GetStockTransfersQuery command, CancellationToken ct)
    {
        var rows = await unit.StockTransfers.ListAsync(query => query.OrderByDescending(item => item.Id).Skip(command.Page * 50).Take(51).Select(item => new StockTransferResponse(item.Id, item.SourceId, item.DestinationId, item.Reference, item.CreatedBy, item.ApprovedBy, item.IssuedAt, item.Lines.Select(line => new StockTransferLineResponse(line.BatchId, line.Quantity, line.Received, line.ProductSnapshot, line.BaseUnit, line.Dispatched, line.Disputed, line.Lost)).ToArray(), item.CancelledAt, item.CancellationReason)), ct).ConfigureAwait(false);
        return AppResponses.Success(Page(rows));
    }

    public async Task<AppResponse<PageResponse<MovementResponse>>> Handle(GetStockMovementsQuery command, CancellationToken ct)
    {
        var rows = await unit.StockMovements.ListAsync(query => query.Where(item => !command.LocationId.HasValue || item.LocationId == command.LocationId.Value).OrderByDescending(item => item.Id).Skip(command.Page * 50).Take(51).Select(item => new MovementResponse(item.Id, item.OperationId, item.LocationId, item.BatchId, item.Delta, item.ProductSnapshot, item.BaseUnit, item.BaseUnitCost, item.CreatedBy, item.OccurredAt)), ct).ConfigureAwait(false);
        var operationIds = rows.Select(x => x.OperationId).Distinct().ToArray();
        var consumption = await unit.StockConsumptionEntries.ListAsync(q => q.Where(x => operationIds.Contains(x.Id)).Select(x => new { x.Id, x.ActorId }), ct).ConfigureAwait(false);
        var actors = consumption.ToDictionary(x => x.Id, x => x.ActorId);
        return AppResponses.Success(Page(rows.Select(x => x with { ActorId = actors.GetValueOrDefault(x.OperationId, x.ActorId) }).ToArray()));
    }

    public async Task<AppResponse<PageResponse<BalanceResponse>>> Handle(GetStockBalancesQuery command, CancellationToken ct)
    {
        DateOnly? date = null;

        if (command.EligibleOnly)
        {
            if (!command.LocationId.HasValue)
            {
                return AppResponses.Failure<PageResponse<BalanceResponse>>("Select one location for its business-date eligibility preview.");
            }

            var location = await ActiveLocationAsync(command.LocationId.Value, ct).ConfigureAwait(false);

            if (location is null)
            {
                return AppResponses.Failure<PageResponse<BalanceResponse>>("The location is unavailable.");
            }

            date = await BusinessDateAsync(location, Now, ct).ConfigureAwait(false);
        }

        var rows = await unit.StockLedger.ReadAsync(command.LocationId, command.Page, date, ct).ConfigureAwait(false);
        return AppResponses.Success(Page(rows.Select(item => new BalanceResponse(item.LocationId, item.BatchId, item.Quantity, item.LedgerQuantity, item.ProductName, item.BaseUnit, item.ExpiryDate, item.IsBlocked, item.LocationKind, item.HeldQuantity)).ToArray()));
    }
}
