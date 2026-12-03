using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.SharedKernel.Dtos.Common;

namespace LP.Application.Features.Operations.StockFoundation;

internal sealed partial class StockFoundationHandler
{
    public Task<AppResponse<Guid>> Handle(CreateLegalOwnerCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
    {
        var request = command.Request;
        var code = request.Code.Trim().ToUpperInvariant();

        if (await unit.LegalOwners.AnyAsync(item => item.Code == code, ct).ConfigureAwait(false))
        {
            return Fail("That legal owner code is already in use.");
        }

        var row = new LegalOwner(code, request.Name, request.RegistrationReference, Actor)
        {
            TenantId = tenant.TenantId
        };

        await unit.LegalOwners.CreateAsync(row, ct).ConfigureAwait(false);
        return await SaveAsync(row.Id, ct).ConfigureAwait(false);
    }, ct);
    }

    public Task<AppResponse<Guid>> Handle(BindBranchOwnerCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
        {
            var branch = await unit.Branches.FirstOrDefaultAsync(item => item.Id == command.Id && item.IsActive, ct).ConfigureAwait(false);

            if (branch is null || !await unit.LegalOwners.AnyAsync(item => item.Id == command.Request.LegalOwnerId, ct).ConfigureAwait(false))
            {
                return Fail("The branch or legal owner is unavailable.");
            }

            if (branch.LegalOwnerId.HasValue && (branch.LegalOwnerId != command.Request.LegalOwnerId || branch.TimeZoneId != command.Request.TimeZoneId))
            {
                return Fail("Existing legal ownership and its stock business time zone cannot be reassigned in this workflow.");
            }

            branch.BindOwner(command.Request.LegalOwnerId, command.Request.TimeZoneId, Actor, Now);
            await unit.Branches.UpdateAsync(branch, ct).ConfigureAwait(false);
            return await SaveAsync(branch.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public Task<AppResponse<Guid>> Handle(CreateIngredientCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
        {
            var code = command.Request.Code.Trim().ToUpperInvariant();

            if (await unit.CatalogIngredients.AnyAsync(item => item.Code == code, ct).ConfigureAwait(false))
            {
                return Fail("That ingredient code is already in use.");
            }

            var row = new CatalogIngredient(code, command.Request.Name, Actor)
            {
                TenantId = tenant.TenantId
            };

            await unit.CatalogIngredients.CreateAsync(row, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public Task<AppResponse<Guid>> Handle(CreateFormulationCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
        {
            var request = command.Request;
            var ids = request.Components.Select(item => item.IngredientId).ToArray();

            if (ids.Distinct().Count() != ids.Length)
            {
                return Fail("List each ingredient once in a formulation.");
            }

            var ingredients = await unit.CatalogIngredients.ListAsync(query => query.Where(item => ids.Contains(item.Id)).Select(item => item.Id), ct).ConfigureAwait(false);

            if (ingredients.Count != ids.Length)
            {
                return Fail("One or more ingredients are unavailable in this chain.");
            }

            var row = new CatalogFormulation(request.Name, request.DosageForm, request.Route, request.Release, request.Source, request.SourceVersion, request.PermittedUse, Actor)
            {
                TenantId = tenant.TenantId
            };

            foreach (var component in request.Components)
            {
                row.Components.Add(new FormulationComponent(row.Id, component.IngredientId, component.Numerator, component.NumeratorUnit, component.Denominator, component.DenominatorUnit, Actor) { TenantId = tenant.TenantId });
            }

            await unit.CatalogFormulations.CreateAsync(row, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public Task<AppResponse<Guid>> Handle(VerifyFormulationCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
        {
            var row = await unit.CatalogFormulations.FirstOrDefaultAsync(item => item.Id == command.Id, ct).ConfigureAwait(false);

            if (row is null || !row.Verify(Actor, command.Request.Evidence, Now))
            {
                return Fail("A different authorized reviewer must verify this formulation and its source evidence.");
            }

            await unit.CatalogFormulations.UpdateAsync(row, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public Task<AppResponse<Guid>> Handle(CreateProductCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
        {
            var r = command.Request;
            var sku = r.Sku.Trim().ToUpperInvariant();

            if (await unit.CatalogProducts.AnyAsync(item => item.Sku == sku, ct).ConfigureAwait(false))
            {
                return Fail("That SKU is already in use.");
            }

            if (r.FormulationId.HasValue && !await unit.CatalogFormulations.AnyAsync(item => item.Id == r.FormulationId.Value && item.VerifiedAt.HasValue, ct).ConfigureAwait(false))
            {
                return Fail("Select a formulation verified for this chain.");
            }

            var row = new CatalogProduct(sku, r.Name, r.Category, r.BaseUnit, r.FormulationId, r.Manufacturer, r.RegistrationReference, r.WholeContainerOnly, r.Source, r.SourceVersion, r.PermittedUse, Actor)
            {
                TenantId = tenant.TenantId
            };

            await unit.CatalogProducts.CreateAsync(row, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public Task<AppResponse<Guid>> Handle(ApproveProductCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
        {
            var row = await unit.CatalogProducts.FirstOrDefaultAsync(item => item.Id == command.Id, ct).ConfigureAwait(false);

            if (row is null || !row.Approve(Actor, command.Request.Evidence, Now))
            {
                return Fail("A different authorized steward must approve the commercial product and source evidence.");
            }

            await unit.CatalogProducts.UpdateAsync(row, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public Task<AppResponse<Guid>> Handle(CreatePackCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
        {
            var r = command.Request;
            var product = await unit.CatalogProducts.FirstOrDefaultAsync(item => item.Id == r.ProductId && item.ApprovedAt.HasValue && item.RetiredAt == null, ct).ConfigureAwait(false);

            if (product is null || !string.Equals(product.BaseUnit, r.BaseUnit.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return Fail("Pack conversion must use the approved product's exact stock base unit.");
            }

            var barcode = string.IsNullOrWhiteSpace(r.Barcode) ? null : r.Barcode.Trim().ToUpperInvariant();

            if (barcode is not null && await unit.ProductPacks.AnyAsync(item => item.Barcode == barcode, ct).ConfigureAwait(false))
            {
                return Fail("That barcode already selects another pack.");
            }

            var row = new ProductPack(product.Id, r.Name, r.UnitsPerPack, product.BaseUnit, barcode, Actor)
            {
                TenantId = tenant.TenantId
            };

            await unit.ProductPacks.CreateAsync(row, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public Task<AppResponse<Guid>> Handle(CreateLocationCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
        {
            var r = command.Request;
            var branch = await unit.Branches.FirstOrDefaultAsync(item => item.Id == r.BranchId && item.IsActive && item.LegalOwnerId.HasValue, ct).ConfigureAwait(false);

            if (branch is null)
            {
                return Fail("Bind an active branch to its legal owner before creating stock locations.");
            }

            var code = r.Code.Trim().ToUpperInvariant();

            if (await unit.StockLocations.AnyAsync(item => item.BranchId == branch.Id && item.Code == code, ct).ConfigureAwait(false))
            {
                return Fail("That location code is already in use in this branch.");
            }

            var row = new StockLocation(branch.Id, branch.LegalOwnerId!.Value, code, r.Name, r.Kind, Actor)
            {
                TenantId = tenant.TenantId
            };

            await unit.StockLocations.CreateAsync(row, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public Task<AppResponse<Guid>> Handle(CreateBatchCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
        {
            var r = command.Request;

            var product = await CurrentProduct(r.ProductId, ct).ConfigureAwait(false);

            if (product is null || !await unit.LegalOwners.AnyAsync(item => item.Id == r.LegalOwnerId, ct).ConfigureAwait(false))
            {
                return Fail("Choose a legal owner and current approved product from this chain.");
            }

            if (r.ExpiryNotApplicable && (product.Category == "Medicine" || !product.AllowsUndatedLots))
            {
                return Fail("This product requires a verified expiry date.");
            }

            var lot = r.Lot.Trim().ToUpperInvariant();

            if (await unit.StockBatches.AnyAsync(item => item.LegalOwnerId == r.LegalOwnerId && item.ProductId == r.ProductId && item.Lot == lot, ct).ConfigureAwait(false))
            {
                return Fail("This owner/product/lot already exists. Its expiry cannot be silently replaced.");
            }

            var row = new StockBatch(r.LegalOwnerId, r.ProductId, lot, r.ExpiryDate, Actor)
            {
                TenantId = tenant.TenantId
            };

            await unit.StockBatches.CreateAsync(row, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public Task<AppResponse<Guid>> Handle(RestrictBatchCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
        {
            var canonical = Canonical(command.Request);
            var replay = await ReplayAsync(command.Request.OperationId, "BatchRestriction", command.Id, canonical, ct).ConfigureAwait(false);

            if (replay is not null)
            {
                return replay;
            }

            if (await unit.StockDocuments.AnyAsync(item => item.Id == command.Request.OperationId, ct).ConfigureAwait(false) || await unit.StockTransfers.AnyAsync(item => item.Id == command.Request.OperationId, ct).ConfigureAwait(false) || await AuthorityOperationTakenAsync(command.Request.OperationId, ct).ConfigureAwait(false))
            {
                return Fail("That operation identifier is already in use.");
            }

            var row = await unit.StockBatches.FirstOrDefaultAsync(item => item.Id == command.Id, ct).ConfigureAwait(false);

            if (row is null)
            {
                return Fail("That batch is unavailable.");
            }

            if (row.RecalledAt.HasValue)
            {
                return Fail("The recall is retained separately from routine batch restrictions.");
            }

            var now = Now;
            row.Restrict(command.Request.IsBlocked, command.Request.Reason, Actor, now);
            await unit.StockBatches.UpdateAsync(row, ct).ConfigureAwait(false);
            await unit.InventoryEvents.CreateAsync(new InventoryEvent(command.Request.OperationId, "BatchRestriction", row.Id, canonical, Actor, now) { TenantId = tenant.TenantId }, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }
}
