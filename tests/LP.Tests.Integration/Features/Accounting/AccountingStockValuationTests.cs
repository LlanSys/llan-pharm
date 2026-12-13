using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using LP.SharedKernel.Features.Accounting.Stock.Dtos;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.Tests.Integration.TestFixtures;

namespace LP.Tests.Integration.Features.Accounting;

/// <summary>Committed stock work reaches the ledger at moving average cost, and the subledger reconciles to the GL.</summary>
[Collection("Starter API")]
public sealed class AccountingStockValuationTests(LlanPharmWebApplicationFactory factory)
{
    private const string Root = "/api/v1/accounting/";
    private const string Stock = "/api/v1/operations/stock/";
    private const string StockPermissions = "branches.view,branches.manage,catalog.view,catalog.manage,catalog.approve,stock.view,stock.manage,stock.approve,stock.transfer";
    private const string Accountant = "accounting.view,accounting.configure,accounting.prepare_journals,accounting.post_journals,accounting.manage_periods";
    private static readonly int Year = TimeProvider.System.GetUtcNow().Year;

    [Fact]
    public async Task StockWorkPostsAtMovingAverageAndReconcilesAcrossTransfersAndLosses()
    {
        using var data = await Prepare();

        await Document(data, data.LocationA, data.BatchA, "Opening", "OPEN-A", 100, 10m);
        await Document(data, data.LocationA, data.BatchA, "Receipt", "GRN-1", 50, 13m);
        await Document(data, data.LocationA, data.BatchA, "Adjustment", "EXP-1", 140, 0m, StockAdjustmentReasonCodes.Expiry);

        var run = await Process(data.Approver);
        Assert.Equal(new StockPostingRunResponse(3, 3, 0, 0, 0), run);
        Assert.Equal(new StockPostingRunResponse(0, 0, 0, 0, 0), await Process(data.Approver));

        var posted = await Postings(data, StockPostingStatuses.Posted);
        Assert.Equal([1_000m, 650m, 110m], posted.OrderBy(item => item.RecordedAt).Select(item => item.Value!.Value));
        Assert.All(posted, item => Assert.NotNull(item.JournalId));
        var expiry = await Journal(data, Assert.Single(posted, item => item.Reference == "EXP-1").JournalId!.Value);
        Assert.Equal("Posted", expiry.Summary.Status);
        Assert.Equal(110m, Assert.Single(expiry.Lines, line => line.AccountCode == "5200").Debit);

        var valuation = await Valuation(data);
        Assert.Equal(1_540m, valuation.SubledgerValue);
        Assert.Equal(11m, Assert.Single(valuation.Rows).AverageCost);
        Assert.Equal(0m, valuation.Difference);

        // Issue forty, receive thirty and confirm ten lost in transit.
        var transfer = await StockPost(data.Stock, "transfers", new CreateStockTransferRequest(Guid.CreateVersion7(), data.LocationA, data.LocationB, "TRF-1", [new(data.BatchA, 40)]));
        await StockPost(data.StockReviewer, $"transfers/{transfer}/approve", new ApprovalRequest("Approved transfer"));
        await StockPost(data.Stock, $"transfers/{transfer}/issue", null);
        Assert.Equal(new StockPostingRunResponse(1, 1, 0, 0, 0), await Process(data.Approver));

        var inTransit = await Valuation(data);
        Assert.Equal(440m, inTransit.InTransitValue);
        Assert.Equal(40, Assert.Single(inTransit.Rows).InTransitQuantity);
        Assert.Equal(0m, inTransit.Difference);

        await StockPost(data.Stock, $"transfers/{transfer}/receive", new ReceiveStockTransferRequest(Guid.CreateVersion7(), "RCV-1", [new(data.BatchA, 30)]));
        var shortage = new ReportTransferDiscrepancyRequest(Guid.CreateVersion7(), data.BatchA, 10, "SHORT-1", "Ten missing on arrival");
        await StockPost(data.Stock, $"transfers/{transfer}/discrepancies", shortage);
        await StockPost(data.StockReviewer, $"transfers/{transfer}/discrepancies/{shortage.OperationId:D}/review",
            new ReviewTransferDiscrepancyRequest(Guid.CreateVersion7(), true, "Carrier confirmed the loss"));
        Assert.Equal(new StockPostingRunResponse(2, 2, 0, 0, 0), await Process(data.Approver));

        var owner = await Valuation(data);
        var row = Assert.Single(owner.Rows);
        Assert.Equal(130, row.Quantity);
        Assert.Equal(0, row.InTransitQuantity);
        Assert.Equal(1_430m, owner.SubledgerValue);
        Assert.Equal(0m, owner.InTransitValue);
        Assert.Equal(1_430m, owner.ControlBalance);
        Assert.Equal(0m, owner.Difference);
        Assert.Equal(0, owner.OpenPostings);

        var branchB = await Valuation(data, data.BranchB);
        Assert.Equal(30, Assert.Single(branchB.Rows).Quantity);
        Assert.Equal(330m, branchB.OnHandValue);
        Assert.Equal(330m, branchB.ControlBalance);

        var loss = Assert.Single(await Postings(data, StockPostingStatuses.Posted), item => item.SourceKind == "TransferLoss");
        Assert.Equal(110m, loss.Value);
        Assert.Equal(data.BranchB, Assert.Single(loss.Lines).BranchId);
    }

    [Fact]
    public async Task AnUncostedIncreaseFailsHoldsLaterWorkAndPostsOnceSomeoneEntersACost()
    {
        using var data = await Prepare();

        await Document(data, data.LocationA, data.BatchA, "Adjustment", "FOUND-1", 5, 0m, StockAdjustmentReasonCodes.Found);
        await Document(data, data.LocationA, data.BatchA, "Adjustment", "DMG-1", 4, 0m, StockAdjustmentReasonCodes.Damage);

        Assert.Equal(new StockPostingRunResponse(2, 0, 0, 1, 1), await Process(data.Approver));
        var open = await Postings(data, StockPostingStatuses.Open);
        var failed = Assert.Single(open, item => item.Status == StockPostingStatuses.Failed);
        Assert.Equal("This product has no cost yet. Enter its unit cost on the exception to post it.", failed.StatusReason);
        Assert.StartsWith("Waiting for an earlier stock posting", Assert.Single(open, item => item.Status == StockPostingStatuses.Pending).StatusReason);
        Assert.Equal(2, (await Valuation(data)).OpenPostings);

        using var viewer = Client(data.Tenant, "viewer", "accounting.view");
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsync(Root + "stock-postings/process", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsJsonAsync(Root + $"stock-postings/{failed.Id}/unit-cost", new SupplyStockCostRequest(data.ProductA, 4m))).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Approver.PostAsJsonAsync(Root + $"stock-postings/{failed.Id}/unit-cost", new SupplyStockCostRequest(Guid.CreateVersion7(), 4m))).StatusCode);

        await Post(data.Approver, $"stock-postings/{failed.Id}/unit-cost", new SupplyStockCostRequest(data.ProductA, 4m));
        Assert.Equal(new StockPostingRunResponse(0, 2, 0, 0, 0), await Process(data.Approver));

        var found = Assert.Single(await Postings(data, StockPostingStatuses.Posted), item => item.Reference == "FOUND-1");
        Assert.Equal(20m, found.Value);
        Assert.Equal("approver", Assert.Single(found.Lines).SuppliedBy);
        var valuation = await Valuation(data);
        Assert.Equal(16m, valuation.SubledgerValue);
        Assert.Equal(0m, valuation.Difference);
    }

    [Fact]
    public async Task WriteDownsNeedASecondPersonAndStayInsideTheirWorkspace()
    {
        using var data = await Prepare();
        await Document(data, data.LocationA, data.BatchA, "Opening", "OPEN-A", 200, 18.5m);
        Assert.Equal(new StockPostingRunResponse(1, 1, 0, 0, 0), await Process(data.Approver));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsJsonAsync(Root + "write-downs",
            new CreateWriteDownRequest(data.BookId, data.BranchB, data.ProductA, 100m, Today, "Wrong branch"))).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsJsonAsync(Root + "write-downs",
            new CreateWriteDownRequest(data.BookId, data.BranchA, data.ProductA, 3_700.01m, Today, "More than the stock is worth"))).StatusCode);

        var draft = await Post(data.Preparer, "write-downs", new CreateWriteDownRequest(data.BookId, data.BranchA, data.ProductA, 450m, Today, "Near expiry, sold at a discount"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsync(Root + $"write-downs/{draft}/post", null)).StatusCode);

        var foreignTenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(foreignTenant, "Accounting");
        using var foreign = Client(foreignTenant, "foreign", Accountant);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.PostAsync(Root + $"write-downs/{draft}/post", null)).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.PostAsync(Root + $"write-downs/{draft}/discard", null)).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.GetAsync(Root + $"books/{data.BookId}/stock-valuation")).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.GetAsync(Root + $"books/{data.BookId}/stock-postings")).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.GetAsync(Root + $"books/{data.BookId}/write-downs")).StatusCode);
        Assert.Equal(new StockPostingRunResponse(0, 0, 0, 0, 0), await Process(foreign));
        var posting = Assert.Single(await Postings(data, StockPostingStatuses.Posted));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.PostAsJsonAsync(Root + $"stock-postings/{posting.Id}/unit-cost", new SupplyStockCostRequest(data.ProductA, 1m))).StatusCode);

        await Post(data.Approver, $"write-downs/{draft}/post", null);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsync(Root + $"write-downs/{draft}/discard", null)).StatusCode);

        var row = Assert.Single(await Get<IReadOnlyList<WriteDownResponse>>(data.Approver, $"books/{data.BookId}/write-downs"));
        Assert.Equal("Posted", row.Status);
        Assert.Equal("approver", row.PostedBy);
        var journal = await Journal(data, row.JournalId!.Value);
        Assert.Equal(450m, Assert.Single(journal.Lines, line => line.AccountCode == "5300").Debit);

        var valuation = await Valuation(data);
        var product = Assert.Single(valuation.Rows);
        Assert.Equal(200, product.Quantity);
        Assert.Equal(16.25m, product.AverageCost);
        Assert.Equal(3_250m, valuation.SubledgerValue);
        Assert.Equal(0m, valuation.Difference);
    }

    private static DateOnly Today => DateOnly.FromDateTime(TimeProvider.System.GetUtcNow().UtcDateTime);

    private async Task<Data> Prepare()
    {
        var tenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant, "Accounting");
        var stock = Client(tenant, "stock-clerk", StockPermissions);
        var reviewer = Client(tenant, "stock-reviewer", StockPermissions);
        var owner = await StockPost(stock, "owners", new CreateLegalOwnerRequest("OWNER", "Synthetic pharmacy owner", "TEST-REG"));
        var branchA = await Branch(stock, "BRA");
        var branchB = await Branch(stock, "BRB");
        await StockPost(stock, $"branches/{branchA}/owner", new BindBranchOwnerRequest(owner, "Africa/Nairobi"));
        await StockPost(stock, $"branches/{branchB}/owner", new BindBranchOwnerRequest(owner, "Africa/Nairobi"));
        var locationA = await StockPost(stock, "locations", new CreateLocationRequest(branchA, "AVAILABLE", "Branch A store", "Available"));
        var locationB = await StockPost(stock, "locations", new CreateLocationRequest(branchB, "AVAILABLE", "Branch B store", "Available"));
        var product = await StockPost(stock, "products", new CreateProductRequest("SYN", "Synthetic stock", "Retail", "each", null, "Synthetic maker", "", false, "Fixture master", "1", "Test use only"));
        await StockPost(reviewer, $"products/{product}/approve", new ApprovalRequest("Reviewed fixture master"));
        var batch = await StockPost(stock, "batches", new CreateBatchRequest(owner, product, "LOT-A", Today.AddDays(400)));
        var preparer = Client(tenant, "preparer", Accountant);
        var approver = Client(tenant, "approver", Accountant);
        var book = await Post(approver, "books", new CreateBookRequest(owner, "MAIN", Year));
        return new Data(tenant, stock, reviewer, preparer, approver, branchA, branchB, locationA, locationB, product, batch, book);
    }

    // Adjustments carry the counted quantity; Operations derives the movement from what the location held.
    private static async Task Document(Data data, Guid location, Guid batch, string kind, string reference, long quantity, decimal cost, string? reason = null)
    {
        var id = await StockPost(data.Stock, "documents", new CreateStockDocumentRequest(Guid.CreateVersion7(), location, kind, reference,
            "Synthetic reviewed source", [new(batch, quantity, null, cost)], reason));
        await StockPost(data.StockReviewer, $"documents/{id}/post", new ApprovalRequest("Checked"));
    }

    private static async Task<StockPostingRunResponse> Process(HttpClient client)
    {
        using var response = await client.PostAsync(Root + "stock-postings/process", null);
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<AppResponse<StockPostingRunResponse>>())!.Data!;
    }

    private static async Task<IReadOnlyList<StockPostingResponse>> Postings(Data data, string status)
    {
        return (await Get<LedgerPage<StockPostingResponse>>(data.Approver, $"books/{data.BookId}/stock-postings?status={status}")).Items;
    }

    private static Task<StockValuationResponse> Valuation(Data data, Guid? branch = null)
    {
        return Get<StockValuationResponse>(data.Approver, $"books/{data.BookId}/stock-valuation" + (branch is null ? "" : $"?branchId={branch:D}"));
    }

    private static Task<JournalResponse> Journal(Data data, Guid id)
    {
        return Get<JournalResponse>(data.Approver, $"journals/{id}");
    }

    private HttpClient Client(Guid tenant, string actor, string permissions)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TestAuthHandler.AuthenticationScheme);
        client.DefaultRequestHeaders.Add("X-Test-TenantId", tenant.ToString());
        client.DefaultRequestHeaders.Add("X-Test-UserId", actor);
        client.DefaultRequestHeaders.Add("X-Test-Permissions", permissions);
        client.DefaultRequestHeaders.Add("X-Test-Mfa", "true");
        return client;
    }

    private static async Task<Guid> Branch(HttpClient client, string code)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/operations/branches", new CreateBranchRequest(code, code));
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<AppResponse<BranchResponse>>())!.Data!.Id;
    }

    private static async Task<Guid> StockPost(HttpClient client, string route, object? body)
    {
        using var response = body is null ? await client.PostAsync(Stock + route, null) : await client.PostAsJsonAsync(Stock + route, body);
        Assert.True(response.IsSuccessStatusCode, $"{route} {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<AppResponse<Guid>>())!.Data;
    }

    private static async Task<Guid> Post(HttpClient client, string route, object? body)
    {
        using var response = body is null ? await client.PostAsync(Root + route, null) : await client.PostAsJsonAsync(Root + route, body);
        Assert.True(response.IsSuccessStatusCode, $"{route} {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<AppResponse<Guid>>())!.Data;
    }

    private static async Task<T> Get<T>(HttpClient client, string route)
    {
        using var response = await client.GetAsync(Root + route);
        Assert.True(response.IsSuccessStatusCode, $"{route} {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<AppResponse<T>>())!.Data!;
    }

    private sealed record Data(Guid Tenant, HttpClient Stock, HttpClient StockReviewer, HttpClient Preparer, HttpClient Approver,
        Guid BranchA, Guid BranchB, Guid LocationA, Guid LocationB, Guid ProductA, Guid BatchA, Guid BookId) : IDisposable
    {
        public void Dispose()
        {
            Stock.Dispose();
            StockReviewer.Dispose();
            Preparer.Dispose();
            Approver.Dispose();
        }
    }
}
