using System.Net;
using System.Net.Http.Json;
using LP.Application.Features.Operations.StockJournal;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.SharedKernel.Features.Operations.StockJournal.Dtos;

namespace LP.Tests.Integration.Features.Operations;

public sealed partial class StockFoundationTests
{
    [Fact]
    public async Task CatalogProductLifecycleKeepsEarlierSnapshotsAndRetiresOnlyAfterSettlement()
    {
        using var data = await Prepare();
        await Open(data, 100);
        using var device = await RegisterDevice(data, "Product lifecycle till");
        var (window, grants) = await ConsumableWindow(data, device, quantities: [20]);
        var route = $"products/{data.ProductId:D}/changes";
        var terms = new CatalogProductTerms("Renamed synthetic item", "Synthetic updated source", "2", "Test use only",
            false, null, null, false);

        var proposal = new ProposeCatalogProductChangeRequest(Guid.CreateVersion7(), 1, "Revise", terms, "Synthetic correction");
        var change = await Post(data.Creator, route, proposal);
        Assert.Equal(change, await Post(data.Creator, route, proposal));
        var competing = await Post(data.Creator, route, proposal with
        {
            OperationId = Guid.CreateVersion7(), Terms = terms with { Name = "Competing synthetic description" }
        });

        var review = new ReviewCatalogProductChangeRequest(Guid.CreateVersion7(), true, "Synthetic source checked");
        await ProductRequestDenied(data.Creator, route + $"/{change:D}/review", review);
        Assert.Equal(change, await Post(data.Reviewer, route + $"/{change:D}/review", review));
        Assert.Equal(change, await Post(data.Reviewer, route + $"/{change:D}/review", review));
        await ProductRequestDenied(data.Reviewer, route + $"/{competing:D}/review", review with { OperationId = Guid.CreateVersion7() });

        var product = Assert.Single((await Read<ProductResponse>(data.Creator, "products")).Items);
        Assert.Equal(2, product.Version);
        Assert.Equal("Renamed synthetic item", product.Name);
        var posted = Assert.Single((await Read<StockDocumentResponse>(data.Creator, "documents")).Items);
        Assert.Contains("Synthetic stock", Assert.Single(posted.Lines).ProductSnapshot, StringComparison.Ordinal);

        var receipt = await Post(data.Creator, "documents", Document(data.LocationId, data.BatchId, "Receipt", "CATALOG-V2", 5));
        await Post(data.Reviewer, $"documents/{receipt:D}/post", new ApprovalRequest("Current product snapshot"));
        var movement = Assert.Single((await Read<MovementResponse>(data.Creator, "movements")).Items, x => x.Delta == 5);
        Assert.Contains("Renamed synthetic item", movement.ProductSnapshot, StringComparison.Ordinal);

        var retire = await Post(data.Creator, route, new ProposeCatalogProductChangeRequest(Guid.CreateVersion7(), 2,
            "Retire", null, "Synthetic permanent withdrawal"));

        var retireReview = review with { OperationId = Guid.CreateVersion7(), Evidence = "Synthetic withdrawal checked" };
        await ProductRequestDenied(data.Reviewer, route + $"/{retire:D}/review", retireReview);
        var settlement = await SettlementRequest(device, data.Tenant, window, grants, 0, new string('0', 64));
        await SendAuthority<JournalSignedResponse>(device.Client, JournalRoot + "settle", settlement);
        await Post(data.Reviewer, route + $"/{retire:D}/review", retireReview);
        var retired = Assert.Single((await Read<ProductResponse>(data.Creator, "products")).Items);
        Assert.NotNull(retired.RetiredAt);
        Assert.Equal(3, retired.Version);
        Assert.Equal(105, Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items).Quantity);
        Assert.Empty((await Read<PackResponse>(data.Creator, "packs")).Items);
        Assert.Empty((await Read<BalanceResponse>(data.Creator, $"balances?locationId={data.LocationId:D}&eligibleOnly=true")).Items);
        using var scan = await data.Creator.GetAsync(Root + "barcode?code=syn-100");
        Assert.Equal(HttpStatusCode.NotFound, scan.StatusCode);
        await ProductRequestDenied(data.Creator, "batches", new CreateBatchRequest(data.OwnerId, data.ProductId, "AFTER-RETIRE", Future(5)));
        var history = (await Read<CatalogProductChangeResponse>(data.Creator, route)).Items;
        Assert.Equal("Synthetic stock", Assert.Single(history, x => x.Id == change).PreviousTerms.Name);
        Assert.Equal(3, Assert.Single(history, x => x.Id == retire).PublishedVersion);
    }

    [Fact]
    public async Task CatalogProductLifecycleRequiresApprovedUndatedLotsAndSignedWholePackMultiples()
    {
        using var data = await Prepare();
        var productId = await Post(data.Creator, "products", new CreateProductRequest("SUPPLY", "Synthetic sealed item",
            "Consumable", "each", null, "Synthetic manufacturer", "", true, "Synthetic terms", "1", "Test only"));

        await Post(data.Reviewer, $"products/{productId:D}/approve", new ApprovalRequest("Synthetic consumable approved"));
        var undated = new CreateBatchRequest(data.OwnerId, productId, "NO-EXPIRY", null, true);
        await ProductRequestDenied(data.Creator, "batches", undated);

        var route = $"products/{productId:D}/changes";
        var terms = new CatalogProductTerms("Synthetic sealed item", "Synthetic policy evidence", "2", "Test only",
            true, 5, 10, true);

        var proposal = new ProposeCatalogProductChangeRequest(Guid.CreateVersion7(), 1, "Revise", terms, "Explicit synthetic policy");
        await ProductRequestDenied(data.Creator, route, proposal with { Terms = terms with { SupplyPackUnits = 3 } });
        var change = await Post(data.Creator, route, proposal);
        await Post(data.Reviewer, route + $"/{change:D}/review",
            new ReviewCatalogProductChangeRequest(Guid.CreateVersion7(), true, "Synthetic policy approved"));

        var batch = await Post(data.Creator, "batches", undated);
        Assert.Null(Assert.Single((await Read<BatchResponse>(data.Creator, "batches")).Items, x => x.Id == batch).ExpiryDate);
        var opening = await Post(data.Creator, "documents", Document(data.LocationId, batch, "Opening", "CATALOG-UNDATED", 30));
        await Post(data.Reviewer, $"documents/{opening:D}/post", new ApprovalRequest("Synthetic opening quantity"));
        Assert.Equal(batch, Assert.Single((await Read<BalanceResponse>(data.Creator, $"balances?locationId={data.LocationId:D}&eligibleOnly=true")).Items).BatchId);

        using var device = await RegisterDevice(data, "Sealed container till");
        using var staff = await NewJournalStaff(data);
        var window = Guid.CreateVersion7();
        await Post(data.Creator, "authority/windows", new OpenAuthorityWindowRequest(window, device.Id, "SEALED-TILL", 720, true));
        await ProductRequestDenied(data.Creator, "authority/allocations",
            new IssueStockAllocationRequest(Guid.CreateVersion7(), window, data.LocationId, batch, 5, "HALF-PACK"));

        var grant = await Post(data.Creator, "authority/allocations",
            new IssueStockAllocationRequest(Guid.CreateVersion7(), window, data.LocationId, batch, 20, "SEALED-PACKS"));

        var delivery = await Download(device, data.Tenant);
        var grantEnvelope = Assert.Single(delivery.Items).Grant;
        var payload = Assert.IsType<StockAllocationPayload>(InventoryJournalProtocol.Decode<StockAllocationPayload>(grantEnvelope.Payload));
        Assert.Equal("inventory-12h-v2", payload.PolicyVersion);
        Assert.Null(payload.ExpiryDate);
        Assert.Equal(10, payload.SupplyIncrement);

        var authority = await AuthorizeJournalStaff(data, device, window, staff);
        var now = TimeProvider.System.GetUtcNow();
        var partial = JournalEntry(data, device, window, authority, staff, 1, new string('0', 64), now, new JournalLine(grant, 5));

        using (var rejected = await device.Client.PostAsJsonAsync(JournalRoot + "upload",
            await UploadRequest(device, data.Tenant, window, partial)))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, rejected.StatusCode);
        }
        var valid = JournalEntry(data, device, window, authority, staff, 1, new string('0', 64), now, new JournalLine(grant, 10));
        var accepted = JournalWatermark(await SendAuthority<JournalSignedResponse>(device.Client, JournalRoot + "upload",
            await UploadRequest(device, data.Tenant, window, valid)));

        Assert.Equal(1, accepted.AcceptedSequence);
        var balance = Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items);
        Assert.Equal(20, balance.Quantity);
        Assert.Equal(10, balance.HeldQuantity);
        var settlement = await SettlementRequest(device, data.Tenant, window, [grant], 1, accepted.AcceptedHash);
        await SendAuthority<JournalSignedResponse>(device.Client, JournalRoot + "settle", settlement);

        var requireDate = await Post(data.Creator, route, proposal with
        {
            OperationId = Guid.CreateVersion7(), ExpectedVersion = 2, Terms = terms with { AllowsUndatedLots = false }
        });

        await ProductRequestDenied(data.Reviewer, route + $"/{requireDate:D}/review",
            new ReviewCatalogProductChangeRequest(Guid.CreateVersion7(), true, "Existing undated lot must stay governed"));
    }

    [Fact]
    public async Task CatalogProductLifecycleRequiresNewRegimenReviewAfterProvenanceChanges()
    {
        using var fixture = await ProfessionalSetup();
        var (path, productId) = await PrepareRegimen(fixture);
        SetClinicalPermissions(fixture.Tech.Client, RegimenPermissions);
        var draft = await PostRegimen(fixture.Tech.Client, path, RegimenDraft(productId));
        var product = Assert.Single((await Read<ProductResponse>(fixture.Data.Creator, "products")).Items, x => x.Id == productId);
        var route = $"products/{productId:D}/changes";
        var changed = await Post(fixture.Data.Creator, route,
            new ProposeCatalogProductChangeRequest(Guid.CreateVersion7(), 1, "Revise",
                new CatalogProductTerms(product.Name, "Independently corrected synthetic provenance", product.SourceVersion,
                    product.PermittedUse, false, null, null, false), "Synthetic provenance correction"));

        await Post(fixture.Data.Reviewer, route + $"/{changed:D}/review",
            new ReviewCatalogProductChangeRequest(Guid.CreateVersion7(), true, "Synthetic provenance verified"));

        var request = new ReviewPrescriptionRegimenRequest(Guid.CreateVersion7(), draft.Id, 4, "Synthetic clinical check");
        using var denied = await fixture.Reviewer.Client.PostAsJsonAsync(path + "/review", request);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, denied.StatusCode);

        var current = await PostRegimen(fixture.Tech.Client, path, draft.Details with
        {
            OperationId = Guid.CreateVersion7(), ExpectedRevision = 1
        });

        Assert.Equal(2, current.Product.CatalogVersion);
        var confirmed = await PostRegimen(fixture.Reviewer.Client, path + "/review",
            request with { OperationId = Guid.CreateVersion7(), RevisionId = current.Id });

        Assert.Equal(4, confirmed.Review!.ConfirmedQuantity);
    }

    private static async Task ProductRequestDenied(HttpClient client, string route, object request)
    {
        using var response = await client.PostAsJsonAsync(Root + route, request);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }
}
