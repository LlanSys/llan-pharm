using LP.Application.Features.ControlPlane.Demo;
using LP.Domain.Features.Operations.Branches.Entities;
using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.Domain.Shared.Contracts.Common;
using LP.Persistence.Features.Operations.DataContext;
using System.Text.Json;
using LP.SharedKernel.Features.ControlPlane.Demo;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using Microsoft.EntityFrameworkCore;

namespace LP.Infrastructure.Features.Operations.Demo;

/// <summary>
/// Makes sure the demo workspace has one fictional legal owner with two branches and a small, fictional stock history:
/// three non-medicine products, opening stock at both branches, a supplier receipt and an expiry adjustment. Stock is
/// added once; the fixture never removes what demo users added.
/// </summary>
internal sealed class OperationsDemoFixture(OperationsDBContext context, ICurrentTenantProvider tenant, TimeProvider clock) : IDemoFixture
{
    internal const string OwnerCode = "MWANGAZA";
    private const string Actor = "demo-setup";
    private const string Clerk = "demo-stock-clerk";
    private const string Pharmacist = "demo-pharmacist";
    private static readonly (string Code, string Name)[] Branches = [("WESTGATE", "Westgate Road (demo)"), ("RIVERSIDE", "Riverside (demo)")];

    public int Version => 2;

    public async Task ResetAsync(CancellationToken cancellationToken)
    {
        if (tenant.TenantId != DemoWorkspace.TenantId)
        {
            throw new InvalidOperationException("Demo fixtures cannot target a customer workspace.");
        }

        var owner = await context.LegalOwners.FirstOrDefaultAsync(item => item.Code == OwnerCode, cancellationToken).ConfigureAwait(false);

        if (owner is null)
        {
            owner = new LegalOwner(OwnerCode, "Mwangaza Community Pharmacy Ltd (fictional demo)", "DEMO-PVT-0001", Actor) { TenantId = tenant.TenantId };
            context.LegalOwners.Add(owner);
        }

        foreach (var (code, name) in Branches)
        {
            var branch = await context.Branches.FirstOrDefaultAsync(item => item.Code == code, cancellationToken).ConfigureAwait(false);

            if (branch is null)
            {
                branch = new PharmacyBranch { TenantId = tenant.TenantId, Code = code, Name = name, CreatedBy = Actor };
                context.Branches.Add(branch);
            }

            branch.BindOwner(owner.Id, "Africa/Nairobi", Actor, clock.GetUtcNow());
        }

        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await AddStockAsync(owner, cancellationToken).ConfigureAwait(false);
    }

    private async Task AddStockAsync(LegalOwner owner, CancellationToken cancellationToken)
    {
        if (await context.StockLocations.AnyAsync(item => item.Code == "DEMO-SHELF", cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var codes = Branches.Select(item => item.Code).ToArray();
        var branches = await context.Branches.Where(item => codes.Contains(item.Code)).OrderBy(item => item.Code).ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        var west = branches.Single(item => item.Code == "WESTGATE");
        var river = branches.Single(item => item.Code == "RIVERSIDE");
        var westShelf = new StockLocation(west.Id, owner.Id, "DEMO-SHELF", "Westgate dispensary shelf (demo)", "Available", Actor) { TenantId = tenant.TenantId };
        var riverShelf = new StockLocation(river.Id, owner.Id, "DEMO-SHELF", "Riverside dispensary shelf (demo)", "Available", Actor) { TenantId = tenant.TenantId };
        context.StockLocations.AddRange(westShelf, riverShelf);

        var ors = Product("DEMO-ORS", "Oral rehydration salts sachet (demo)", "sachet", now);
        var thermometer = Product("DEMO-THERMO", "Digital thermometer (demo)", "each", now);
        var sanitiser = Product("DEMO-SANITISER", "Hand sanitiser 500 ml (demo)", "bottle", now);
        var orsBatch = Batch(owner, ors, "ORS-2401", today.AddDays(45));
        var thermometerBatch = Batch(owner, thermometer, "TH-0098", today.AddYears(3));
        var sanitiserBatch = Batch(owner, sanitiser, "HS-5510", today.AddYears(1));
        var sanitiserNew = Batch(owner, sanitiser, "HS-5620", today.AddMonths(18));
        var balances = new Dictionary<(Guid, Guid), StockBalance>();

        // One save per document, as the posting handler does: the save stamps each inventory event's CreatedAt, and the
        // Accounting stock feed reads events in that order. Saved together they would share one timestamp, and the feed's
        // tie-break (event id, random within a millisecond) could queue the expiry before the openings it draws from.
        Post(owner, westShelf, "Opening", "DEMO-OPEN-WESTGATE", "Opening count from the prior system (fictional)", null, balances, now,
            (orsBatch, ors, 400, 18.50m), (thermometerBatch, thermometer, 40, 650m), (sanitiserBatch, sanitiser, 120, 240m));
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        Post(owner, riverShelf, "Opening", "DEMO-OPEN-RIVERSIDE", "Opening count from the prior system (fictional)", null, balances, now,
            (orsBatch, ors, 200, 18.50m), (thermometerBatch, thermometer, 15, 650m), (sanitiserBatch, sanitiser, 60, 240m));
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        Post(owner, riverShelf, "Receipt", "DEMO-GRN-0001", "Delivery note DN-7731 from a fictional supplier", null, balances, now,
            (sanitiserNew, sanitiser, 48, 255m));
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        Post(owner, westShelf, "Adjustment", "DEMO-ADJ-0001", "Sachets past their use-by date removed from the shelf",
            StockAdjustmentReasonCodes.Expiry, balances, now, (orsBatch, ors, -30, 0m));
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    private CatalogProduct Product(string sku, string name, string unit, DateTimeOffset now)
    {
        var product = new CatalogProduct(sku, name, "Retail", unit, null, "Fictional maker", "", false, "Demo master", "1", "Demo use only", Actor)
        {
            TenantId = tenant.TenantId
        };
        product.Approve(Pharmacist, "Reviewed demo master (fictional)", now);
        context.CatalogProducts.Add(product);
        return product;
    }

    private StockBatch Batch(LegalOwner owner, CatalogProduct product, string lot, DateOnly expiry)
    {
        var batch = new StockBatch(owner.Id, product.Id, lot, expiry, Actor) { TenantId = tenant.TenantId };
        context.StockBatches.Add(batch);
        return batch;
    }

    /// <summary>
    /// Writes one reviewed and posted stock document the way the posting handler does: document and lines, the inventory
    /// event, the movements and the balances, all agreeing. A negative quantity on an adjustment removes stock.
    /// </summary>
    private void Post(LegalOwner owner, StockLocation location, string kind, string reference, string reason, string? reasonCode,
        Dictionary<(Guid, Guid), StockBalance> balances, DateTimeOffset now,
        params (StockBatch Batch, CatalogProduct Product, long Quantity, decimal UnitCost)[] lines)
    {
        var id = Guid.CreateVersion7();
        var canonical = JsonSerializer.Serialize(new CreateStockDocumentRequest(id, location.Id, kind, reference, reason,
            lines.Select(line => new StockInputLine(line.Batch.Id, line.Quantity, null, line.UnitCost)).ToArray(), reasonCode));
        var document = new StockDocument(id, owner.Id, location.Id, kind, reference, reason, canonical, Clerk, reasonCode)
        {
            TenantId = tenant.TenantId
        };

        foreach (var line in lines)
        {
            var key = (location.Id, line.Batch.Id);

            if (!balances.TryGetValue(key, out var balance))
            {
                balance = new StockBalance(location.Id, line.Batch.Id, Actor) { TenantId = tenant.TenantId };
                balances[key] = balance;
                context.StockBalances.Add(balance);
            }

            var current = balance.Quantity;
            var snapshot = line.Product.Sku + " | " + line.Product.Name;
            document.Lines.Add(new StockDocumentLine(id, line.Batch.Id, line.Quantity, kind == "Receipt" ? null : current,
                kind == "Adjustment" ? current + line.Quantity : line.Quantity, 1, line.UnitCost, snapshot, line.Product.BaseUnit, Clerk)
            {
                TenantId = tenant.TenantId
            });
            balance.Apply(line.Quantity);
            context.StockMovements.Add(new StockMovement(id, owner.Id, location.Id, line.Batch.Id, line.Quantity, snapshot,
                line.Product.BaseUnit, kind == "Adjustment" ? null : line.UnitCost, Pharmacist, now) { TenantId = tenant.TenantId });
        }

        document.MarkPosted(Pharmacist, "Checked against the count sheet (fictional)", now);
        context.StockDocuments.Add(document);
        context.InventoryEvents.Add(new InventoryEvent(id, "DocumentPosted", id, canonical, Pharmacist, now) { TenantId = tenant.TenantId });
    }
}
