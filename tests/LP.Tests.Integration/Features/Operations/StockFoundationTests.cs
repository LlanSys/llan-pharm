using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using LP.Domain.Shared.Contracts.Common;
using LP.Persistence.Features.Operations.DataContext;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LP.Tests.Integration.Features.Operations;

[Collection("Starter API")]
public sealed partial class StockFoundationTests(LlanPharmWebApplicationFactory factory)
{
    private const string Root = "/api/v1/operations/stock/";
    private const string Permissions = "branches.view,branches.manage,catalog.view,catalog.manage,catalog.approve,stock.view,stock.manage,stock.approve,stock.transfer,stock.allocate,tills.manage";
    [Fact]
    public async Task TenantPermissionsMfaAndLegalOwnershipAreEnforced()
    {
        using var data = await Prepare();
        await Open(data, 20);
        var foreignTenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(foreignTenant);
        using var foreign = Client(foreignTenant, "foreign");
        using var anonymous = factory.CreateClient();
        using var denied = Client(data.Tenant, "denied", "");
        using var noMfa = Client(data.Tenant, "no-mfa", Permissions, false);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Root + "products")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await denied.GetAsync(Root + "products")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await noMfa.GetAsync(Root + "products")).StatusCode);
        Assert.Empty((await Read<ProductResponse>(foreign, "products")).Items);
        Assert.Empty((await Read<BalanceResponse>(foreign, "balances")).Items);
        Assert.Empty((await Read<MovementResponse>(foreign, "movements")).Items);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.PostAsJsonAsync(Root + "batches", new CreateBatchRequest(data.OwnerId, data.ProductId, "FOREIGN", Future(20)))).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + $"branches/{data.BranchId}/owner", new BindBranchOwnerRequest(data.OwnerId, "UTC"))).StatusCode);
        var otherOwner = await Post(data.Creator, "owners", new CreateLegalOwnerRequest("OTHER", "Other entity", "REG-OTHER"));
        var otherBranch = await Branch(data.Creator, "OTHER");
        await Post(data.Creator, $"branches/{otherBranch}/owner", new BindBranchOwnerRequest(otherOwner, "Africa/Nairobi"));
        var otherLocation = await Post(data.Creator, "locations", new CreateLocationRequest(otherBranch, "MAIN", "Other store", "Available"));
        var crossing = new CreateStockTransferRequest(Guid.CreateVersion7(), data.LocationId, otherLocation, "CROSS", [new(data.BatchId, 1)]);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + "transfers", crossing)).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + "documents", Document(otherLocation, data.BatchId, "Opening", "WRONG", 1))).StatusCode);
    }

    [Fact]
    public async Task CatalogSeparatesCombinationReleasePacksAndStewardship()
    {
        using var data = await Prepare();
        var ingredientA = await Post(data.Creator, "ingredients", new CreateIngredientRequest("ING-A", "Synthetic ingredient A"));
        var ingredientB = await Post(data.Creator, "ingredients", new CreateIngredientRequest("ING-B", "Synthetic ingredient B"));
        var draft = new CreateFormulationRequest("Synthetic combination", "Tablet", "Oral", "Immediate", "Synthetic fixture", "1", "Test use only", [new(ingredientA, 10, "mg", 1, "tablet"), new(ingredientB, 2, "mg", 1, "tablet")]);
        var formulation = await Post(data.Creator, "formulations", draft);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + $"formulations/{formulation}/verify", new ApprovalRequest("self"))).StatusCode);
        var medicine = new CreateProductRequest("MED", "Synthetic combination pack", "Medicine", "tablet", formulation, "Test maker", "Test registration", false, "Fixture", "1", "Test use only");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + "products", medicine)).StatusCode);
        await Post(data.Reviewer, $"formulations/{formulation}/verify", new ApprovalRequest("Checked source components"));
        var product = await Post(data.Creator, "products", medicine);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + $"products/{product}/approve", new ApprovalRequest("self"))).StatusCode);
        await Post(data.Reviewer, $"products/{product}/approve", new ApprovalRequest("Checked commercial identity"));
        await Post(data.Reviewer, "packs", new CreatePackRequest(product, "Ten", 10, "tablet", "BAR-10"));
        await Post(data.Reviewer, "packs", new CreatePackRequest(product, "Hundred", 100, "tablet", "BAR-100"));
        var scan = await data.Creator.GetFromJsonAsync<AppResponse<PackResponse>>(Root + "barcode?code=bar-100");
        Assert.Equal(100, scan!.Data!.UnitsPerPack);
        Assert.Equal(product, scan.Data.ProductId);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Reviewer.PostAsJsonAsync(Root + "packs", new CreatePackRequest(product, "Wrong dimension", 2, "ml", null))).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Reviewer.PostAsJsonAsync(Root + "packs", new CreatePackRequest(product, "Reused scan", 2, "tablet", "BAR-100"))).StatusCode);
        var modified = await Post(data.Creator, "formulations", draft with
        {
            Name = "Synthetic modified release",
            Release = "Modified"
        });

        var forms = await Read<FormulationResponse>(data.Creator, "formulations");
        Assert.Equal(2, forms.Items.Single(item => item.Id == formulation).Components.Count);
        Assert.NotEqual(forms.Items.Single(item => item.Id == modified).Release, forms.Items.Single(item => item.Id == formulation).Release);
    }

    [Fact]
    public async Task PackReceiptPostsOnceWithImmutableSnapshotsAndSecondPersonApproval()
    {
        using var data = await Prepare();
        var request = new CreateStockDocumentRequest(Guid.CreateVersion7(), data.LocationId, "Opening", "OPEN-PACKS", "Reviewed source count", [new(data.BatchId, 2, data.PackId, 1.234567m)]);
        var id = await Post(data.Creator, "documents", request);
        Assert.Equal(id, await Post(data.Creator, "documents", request));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + "documents", request with
        {
            Reason = "changed"
        })).StatusCode);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + $"documents/{id}/post", new ApprovalRequest("self"))).StatusCode);
        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Post(data.Reviewer, $"documents/{id}/post", new ApprovalRequest("Verified stock sheets"))));
        var position = Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items);
        Assert.Equal(200, position.Quantity);
        Assert.Equal(0, position.HeldQuantity);
        Assert.Equal(200, position.UnallocatedQuantity);
        Assert.Equal(position.Quantity, position.LedgerQuantity);
        var movement = Assert.Single((await Read<MovementResponse>(data.Creator, "movements")).Items);
        Assert.Equal(200, movement.Delta);
        Assert.Equal(1.234567m, movement.BaseUnitCost);
        Assert.Contains("SYN | Synthetic stock", movement.ProductSnapshot, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + "documents", request with
        {
            OperationId = Guid.CreateVersion7()
        })).StatusCode);
    }

    [Fact]
    public async Task CountCutoffRejectsStaleVarianceAndCorrectedDraftRetainsHistory()
    {
        using var data = await Prepare();
        await Open(data, 200);
        var count = await Post(data.Creator, "documents", Document(data.LocationId, data.BatchId, "Adjustment", "COUNT", 180));
        var receipt = await Post(data.Creator, "documents", Document(data.LocationId, data.BatchId, "Receipt", "TRUCK", 20));
        await Post(data.Reviewer, $"documents/{receipt}/post", new ApprovalRequest("Received 20"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Reviewer.PostAsJsonAsync(Root + $"documents/{count}/post", new ApprovalRequest("Stale"))).StatusCode);
        await Post(data.Creator, $"documents/{count}/reject", new RejectStockWorkRequest("Stock moved after count cutoff"));
        var revised = await Post(data.Creator, "documents", Document(data.LocationId, data.BatchId, "Adjustment", "COUNT", 210));
        await Post(data.Reviewer, $"documents/{revised}/post", new ApprovalRequest("Recount after truck receipt"));
        var position = Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items);
        Assert.Equal(210, position.Quantity);
        Assert.Equal(210, position.LedgerQuantity);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + $"documents/{revised}/reject", new RejectStockWorkRequest("Cannot erase"))).StatusCode);
        Assert.Equal(2, (await Read<StockDocumentResponse>(data.Creator, "documents")).Items.Count(item => item.Reference == "COUNT"));
    }

    [Fact]
    public async Task TransferConservesSourceTransitAndPartialReceiptsAcrossRetries()
    {
        using var data = await Prepare();
        await Open(data, 200);
        var id = await Post(data.Creator, "transfers", new CreateStockTransferRequest(Guid.CreateVersion7(), data.LocationId, data.DestinationId, "TRANSFER", [new(data.BatchId, 100)]));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsync(Root + $"transfers/{id}/issue", null)).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + $"transfers/{id}/approve", new ApprovalRequest("self"))).StatusCode);
        await Post(data.Reviewer, $"transfers/{id}/approve", new ApprovalRequest("Approved custody"));
        await Post(data.Creator, $"transfers/{id}/issue", null);
        await Post(data.Creator, $"transfers/{id}/issue", null);
        var part = new ReceiveStockTransferRequest(Guid.CreateVersion7(), "DEST-40", [new(data.BatchId, 40)]);
        await Post(data.Creator, $"transfers/{id}/receive", part);
        await Post(data.Creator, $"transfers/{id}/receive", part);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + $"transfers/{id}/receive", part with
        {
            Reference = "Changed"
        })).StatusCode);

        var transfer = Assert.Single((await Read<StockTransferResponse>(data.Creator, "transfers")).Items);
        Assert.Equal(60, Assert.Single(transfer.Lines).Quantity - transfer.Lines[0].Received);
        Assert.Equal(140, (await Read<BalanceResponse>(data.Creator, "balances")).Items.Sum(item => item.Quantity));
        var receipts = await Task.WhenAll(data.Creator.PostAsJsonAsync(Root + $"transfers/{id}/receive", new ReceiveStockTransferRequest(Guid.CreateVersion7(), "REST-A", [new(data.BatchId, 60)])), data.Creator.PostAsJsonAsync(Root + $"transfers/{id}/receive", new ReceiveStockTransferRequest(Guid.CreateVersion7(), "REST-B", [new(data.BatchId, 60)])));
        Assert.Single(receipts, item => item.IsSuccessStatusCode);
        Assert.Single(receipts, item => item.StatusCode == HttpStatusCode.UnprocessableEntity);
        var balances = (await Read<BalanceResponse>(data.Creator, "balances")).Items;
        Assert.Equal(200, balances.Sum(item => item.Quantity));
        Assert.All(balances, item => Assert.Equal(item.Quantity, item.LedgerQuantity));
    }

    [Fact]
    public async Task ConcurrentIssuesCannotOverdrawSourceAndBlockedTransitRequiresQuarantine()
    {
        using var data = await Prepare();
        await Open(data, 200);
        var first = await Post(data.Creator, "transfers", new CreateStockTransferRequest(Guid.CreateVersion7(), data.LocationId, data.DestinationId, "A", [new(data.BatchId, 150)]));
        var second = await Post(data.Creator, "transfers", new CreateStockTransferRequest(Guid.CreateVersion7(), data.LocationId, data.DestinationId, "B", [new(data.BatchId, 150)]));
        await Post(data.Reviewer, $"transfers/{first}/approve", new ApprovalRequest("Approved A"));
        await Post(data.Reviewer, $"transfers/{second}/approve", new ApprovalRequest("Approved B"));
        var results = await Task.WhenAll(data.Creator.PostAsync(Root + $"transfers/{first}/issue", null), data.Creator.PostAsync(Root + $"transfers/{second}/issue", null));
        Assert.Single(results, item => item.IsSuccessStatusCode);
        var issued = (await Read<StockTransferResponse>(data.Creator, "transfers")).Items.Single(item => item.IssuedAt.HasValue);
        await Post(data.Reviewer, $"batches/{data.BatchId}/restriction", new BatchRestrictionRequest(Guid.CreateVersion7(), true, "Synthetic recall hold"));
        var receipt = new ReceiveStockTransferRequest(Guid.CreateVersion7(), "HELD", [new(data.BatchId, 150)]);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + $"transfers/{issued.Id}/receive", receipt)).StatusCode);
        await Post(data.Creator, $"transfers/{issued.Id}/receive", receipt with
        {
            QuarantineLocationId = data.QuarantineId
        });

        Assert.Empty((await Read<BalanceResponse>(data.Creator, $"balances?eligibleOnly=true&locationId={data.DestinationId}")).Items);
        var stock = (await Read<BalanceResponse>(data.Creator, "balances")).Items;
        Assert.Equal(200, stock.Sum(item => item.Quantity));
        Assert.Equal(150, stock.Single(item => item.LocationId == data.QuarantineId).Quantity);
    }

    [Fact]
    public async Task OpeningImportValidatesEveryRowBeforeChangingAnyStock()
    {
        using var data = await Prepare();
        var duplicate = new PreviewOpeningImportRequest(Guid.CreateVersion7(), data.LocationId, "IMPORT", "Opening sheets", [new("SYN", "NEW", Future(30), 10, 2m), new("syn", "new", Future(30), 20, 2m)]);
        Assert.Equal(HttpStatusCode.BadRequest, (await data.Creator.PostAsJsonAsync(Root + "opening-import/preview", duplicate)).StatusCode);
        Assert.DoesNotContain((await Read<BatchResponse>(data.Creator, "batches")).Items, item => item.Lot == "NEW");
        var valid = duplicate with
        {
            OperationId = Guid.CreateVersion7(),
            Rows = [new("SYN", "NEW", Future(30), 30, 2.5m)]
        };

        var id = await Post(data.Creator, "opening-import/preview", valid);
        Assert.Equal(id, await Post(data.Creator, "opening-import/preview", valid));
        Assert.Empty((await Read<BalanceResponse>(data.Creator, "balances")).Items);
        await Post(data.Reviewer, $"documents/{id}/post", new ApprovalRequest("Approved row totals"));
        Assert.Equal(30, Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items).Quantity);
        var conflict = valid with
        {
            OperationId = Guid.CreateVersion7(),
            Reference = "CONFLICT",
            Rows = [new("SYN", "NEW", Future(31), 1, 2m)]
        };

        Assert.Equal(HttpStatusCode.BadRequest, (await data.Creator.PostAsJsonAsync(Root + "opening-import/preview", conflict)).StatusCode);
    }

    [Fact]
    public async Task ExpiryEligibilityReconciliationAndBranchClosureAreGuarded()
    {
        using var data = await Prepare();
        var expired = await Post(data.Creator, "batches", new CreateBatchRequest(data.OwnerId, data.ProductId, "EXPIRED", Future(-1)));
        var expiryDraft = await Post(data.Creator, "documents", Document(data.LocationId, expired, "Receipt", "BAD-EXPIRY", 1));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Reviewer.PostAsJsonAsync(Root + $"documents/{expiryDraft}/post", new ApprovalRequest("Cannot make it available"))).StatusCode);
        await Post(data.Creator, $"documents/{expiryDraft}/reject", new RejectStockWorkRequest("Quarantine required"));
        await Open(data, 20);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsync($"/api/v1/operations/branches/{data.BranchId}/deactivate", null)).StatusCode);
        var eligible = await Read<BalanceResponse>(data.Creator, $"balances?locationId={data.LocationId}&eligibleOnly=true");
        Assert.Equal(data.BatchId, Assert.Single(eligible.Items).BatchId);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OperationsDBContext>();
        await db.StockBalances.Where(item => item.TenantId == data.Tenant && item.LocationId == data.LocationId && item.BatchId == data.BatchId).IgnoreQueryFilters().ExecuteUpdateAsync(update => update.SetProperty(item => item.Quantity, 999));
        var mismatch = Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items);
        Assert.Equal(999, mismatch.Quantity);
        Assert.Equal(20, mismatch.LedgerQuantity);
        var blocked = await data.Creator.PostAsJsonAsync(Root + "documents", Document(data.LocationId, data.BatchId, "Adjustment", "CORRUPT", 1));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, blocked.StatusCode);
        Assert.Equal(20, Assert.Single((await Read<MovementResponse>(data.Creator, "movements")).Items).Delta);
    }

    [Fact]
    public async Task RetiredCatalogPreservesTenantScopedLedgerHistoryWithoutAuthorizingAvailableStock()
    {
        using var data = await Prepare();
        await Open(data, 20);
        var pendingReceipt = await Post(data.Creator, "documents", Document(data.LocationId, data.BatchId, "Receipt", "BEFORE-RETIREMENT", 5));

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OperationsDBContext>();
            await db.CatalogProducts.IgnoreQueryFilters().Where(item => item.TenantId == data.Tenant && item.Id == data.ProductId).ExecuteUpdateAsync(update => update.SetProperty(item => item.IsDeleted, true));
        }

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Reviewer.PostAsJsonAsync(Root + $"documents/{pendingReceipt}/post", new ApprovalRequest("Retired since preview"))).StatusCode);
        Assert.Empty((await Read<ProductResponse>(data.Creator, "products")).Items);
        var history = Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items);
        Assert.Equal(20, history.Quantity);
        Assert.Equal(20, history.LedgerQuantity);
        Assert.Empty((await Read<BalanceResponse>(data.Creator, $"balances?eligibleOnly=true&locationId={data.LocationId}")).Items);
        var transfer = new CreateStockTransferRequest(Guid.CreateVersion7(), data.LocationId, data.DestinationId, "RETIRED", [new(data.BatchId, 1)]);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + "transfers", transfer)).StatusCode);
        var foreignTenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(foreignTenant);
        using var foreign = Client(foreignTenant, "foreign-history");
        Assert.Empty((await Read<BalanceResponse>(foreign, "balances")).Items);
        Assert.Empty((await Read<MovementResponse>(foreign, "movements")).Items);
    }

    [Fact]
    public async Task ReceiptReferencePreventsDuplicateQuantityAfterClientOperationStateIsLost()
    {
        using var data = await Prepare();
        await Open(data, 200);
        var request = new CreateStockTransferRequest(Guid.CreateVersion7(), data.LocationId,
            data.DestinationId, "SOURCE-REFERENCE", [new(data.BatchId, 100)]);

        var transfer = await Post(data.Creator, "transfers", request);
        var repeatedTransfer = request with
        {
            OperationId = Guid.CreateVersion7(),
            Reference = " source-reference "
        };

        using var duplicateTransfer = await data.Creator.PostAsJsonAsync(Root + "transfers", repeatedTransfer);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, duplicateTransfer.StatusCode);
        var stockReceipt = Document(data.LocationId, data.BatchId, "Receipt", " CARRIER-1 ", 5);
        await Post(data.Creator, "documents", stockReceipt);
        var repeatedDocument = stockReceipt with
        {
            OperationId = Guid.CreateVersion7(),
            Reference = "carrier-1"
        };

        using var duplicateDocument = await data.Creator.PostAsJsonAsync(Root + "documents", repeatedDocument);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, duplicateDocument.StatusCode);
        await Post(data.Reviewer, $"transfers/{transfer}/approve", new ApprovalRequest("Checked shipment"));
        await Post(data.Creator, $"transfers/{transfer}/issue", null);
        var first = new ReceiveStockTransferRequest(Guid.CreateVersion7(), " RECEIPT-40 ",
            [new(data.BatchId, 40)]);

        var second = first with
        {
            OperationId = Guid.CreateVersion7(),
            Reference = "receipt-40"
        };

        var route = Root + $"transfers/{transfer}/receive";
        var attempts = await Task.WhenAll(data.Creator.PostAsJsonAsync(route, first),
            data.Creator.PostAsJsonAsync(route, second));

        Assert.Single(attempts, item => item.IsSuccessStatusCode);
        Assert.Single(attempts, item => item.StatusCode == HttpStatusCode.UnprocessableEntity);

        foreach (var attempt in attempts)
        {
            attempt.Dispose();
        }
        var changed = first with
        {
            OperationId = Guid.CreateVersion7(),
            Lines = [new(data.BatchId, 5)]
        };

        using var duplicate = await data.Creator.PostAsJsonAsync(route, changed);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, duplicate.StatusCode);
        var custody = Assert.Single((await Read<StockTransferResponse>(data.Creator, "transfers")).Items);
        var line = Assert.Single(custody.Lines);
        Assert.Equal(40, line.Received);
        Assert.Equal(60, line.Quantity - line.Received);
        var balances = (await Read<BalanceResponse>(data.Creator, "balances")).Items;
        Assert.Equal(140, balances.Sum(item => item.Quantity));
        Assert.All(balances, item => Assert.Equal(item.Quantity, item.LedgerQuantity));
    }

    private async Task<Data> Prepare()
    {
        var tenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant);
        var creator = Client(tenant, "stock-creator");
        var reviewer = Client(tenant, "stock-reviewer");
        var owner = await Post(creator, "owners", new CreateLegalOwnerRequest("OWNER", "Synthetic owner", "TEST-REG"));
        var branch = await Branch(creator, "SOURCE");
        var destinationBranch = await Branch(creator, "DEST");
        await Post(creator, $"branches/{branch}/owner", new BindBranchOwnerRequest(owner, "Africa/Nairobi"));
        await Post(creator, $"branches/{destinationBranch}/owner", new BindBranchOwnerRequest(owner, "Africa/Nairobi"));
        var location = await Post(creator, "locations", new CreateLocationRequest(branch, "AVAILABLE", "Source store", "Available"));
        var destination = await Post(creator, "locations", new CreateLocationRequest(destinationBranch, "AVAILABLE", "Destination store", "Available"));
        var quarantine = await Post(creator, "locations", new CreateLocationRequest(destinationBranch, "QUARANTINE", "Destination quarantine", "Quarantine"));
        var product = await Post(creator, "products", new CreateProductRequest("SYN", "Synthetic stock", "Retail", "each", null, "Synthetic maker", "", false, "Fixture master", "1", "Test use only"));
        await Post(reviewer, $"products/{product}/approve", new ApprovalRequest("Reviewed fixture master"));
        var pack = await Post(reviewer, "packs", new CreatePackRequest(product, "Hundred", 100, "each", "SYN-100"));
        var batch = await Post(creator, "batches", new CreateBatchRequest(owner, product, "LOT-A", Future(20)));
        return new Data(tenant, creator, reviewer, owner, branch, location, destination, quarantine, product, pack, batch);
    }

    private static DateOnly Future(int days)
    {
        return DateOnly.FromDateTime(TimeProvider.System.GetUtcNow().UtcDateTime).AddDays(days);
    }

    private static CreateStockDocumentRequest Document(Guid location, Guid batch, string kind, string reference, long quantity)
    {
        // Adjustments must say why stock changed; a count correction fits either direction.
        return new(Guid.CreateVersion7(), location, kind, reference, "Synthetic reviewed source", [new(batch, quantity, null, 1m)],
            kind == "Adjustment" ? StockAdjustmentReasonCodes.Correction : null);
    }

    private static async Task Open(Data data, long quantity)
    {
        var id = await Post(data.Creator, "documents", Document(data.LocationId, data.BatchId, "Opening", "OPEN", quantity));
        await Post(data.Reviewer, $"documents/{id}/post", new ApprovalRequest("Opening count checked"));
    }

    private HttpClient Client(Guid tenant, string actor, string permissions = Permissions, bool mfa = true)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TestAuthHandler.AuthenticationScheme);
        client.DefaultRequestHeaders.Add("X-Test-TenantId", tenant.ToString());
        client.DefaultRequestHeaders.Add("X-Test-UserId", actor);
        client.DefaultRequestHeaders.Add("X-Test-Permissions", permissions);

        if (mfa)
        {
            client.DefaultRequestHeaders.Add("X-Test-Mfa", "true");
        }

        return client;
    }

    private static async Task<Guid> Branch(HttpClient client, string code)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/operations/branches", new CreateBranchRequest(code, code));
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<AppResponse<BranchResponse>>())!.Data!.Id;
    }

    private static async Task<Guid> Post(HttpClient client, string route, object? body)
    {
        using var response = body is null ? await client.PostAsync(Root + route, null) : await client.PostAsJsonAsync(Root + route, body);
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<AppResponse<Guid>>())!.Data;
    }

    private static async Task<PageResponse<T>> Read<T>(HttpClient client, string route)
    {
        using var response = await client.GetAsync(Root + route);
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<AppResponse<PageResponse<T>>>())!.Data!;
    }

    private sealed record Data(Guid Tenant, HttpClient Creator, HttpClient Reviewer, Guid OwnerId, Guid BranchId, Guid LocationId, Guid DestinationId, Guid QuarantineId, Guid ProductId, Guid PackId, Guid BatchId) : IDisposable
    {
        public void Dispose()
        {
            Creator.Dispose();
            Reviewer.Dispose();
        }
    }
}
