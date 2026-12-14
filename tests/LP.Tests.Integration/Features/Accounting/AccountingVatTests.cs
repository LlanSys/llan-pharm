using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using LP.Application.Features.Accounting.Posting;
using LP.Domain.Features.Accounting.Tax.Enums;
using LP.Domain.Shared.Contracts.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using LP.SharedKernel.Features.Accounting.Tax.Dtos;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.Tests.Integration.TestFixtures;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace LP.Tests.Integration.Features.Accounting;

/// <summary>Dated tax codes and classifications, tax snapshots on posted lines, and the VAT summary, settlement and adjustments.</summary>
[Collection("Starter API")]
public sealed class AccountingVatTests(LlanPharmWebApplicationFactory factory)
{
    private const string Root = "/api/v1/accounting/";
    private const string Stock = "/api/v1/operations/stock/";
    private const string StockPermissions = "branches.view,branches.manage,catalog.view,catalog.manage,catalog.approve";
    private const string Accountant = "accounting.view,accounting.configure,accounting.prepare_journals,accounting.post_journals,accounting.manage_periods";
    private static readonly int Year = TimeProvider.System.GetUtcNow().Year;

    [Fact]
    public async Task RatesAndClassificationsAreDatedAndAnUnclassifiedProductCannotBeTaxed()
    {
        using var data = await Prepare();
        using var viewer = Client(data.Tenant, "viewer", "accounting.view");

        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsync(Root + $"books/{data.BookId}/tax-codes/kenya-template", null)).StatusCode);
        Assert.Equal(4, await PostFor<int>(data.Approver, $"books/{data.BookId}/tax-codes/kenya-template"));
        Assert.Equal(0, await PostFor<int>(data.Approver, $"books/{data.BookId}/tax-codes/kenya-template"));

        var codes = await Codes(data);
        Assert.Equal(["EXEMPT", "NONVAT", "VAT0", "VAT16"], codes.Select(code => code.Code));
        var vat16 = codes.Single(code => code.Code == "VAT16");
        var exempt = codes.Single(code => code.Code == "EXEMPT");
        Assert.Equal(16m, vat16.CurrentRate);
        Assert.Equal("B", vat16.KraTaxType);
        Assert.False(vat16.KraConfirmed);
        Assert.False(exempt.InputRecoverable);
        await Post(data.Approver, $"tax-codes/{vat16.Id}/confirm-kra", null);
        Assert.True((await Codes(data)).Single(code => code.Code == "VAT16").KraConfirmed);

        // Rates fit their treatment and only move forward in time.
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Approver.PostAsJsonAsync(Root + $"tax-codes/{exempt.Id}/rates",
            new AddTaxRateRequest(Date(2, 1), 5m, "HalfUp"))).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Approver.PostAsJsonAsync(Root + $"tax-codes/{vat16.Id}/rates",
            new AddTaxRateRequest(new DateOnly(2021, 1, 1), 15m, "HalfUp"))).StatusCode);

        // An unclassified product has no tax: neither a quote nor a posting assumes one.
        var unclassified = Assert.Single(await Get<IReadOnlyList<ProductTaxResponse>>(data.Approver, $"books/{data.BookId}/product-tax"));
        Assert.Null(unclassified.TaxCodeId);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Approver.GetAsync(Root
            + $"books/{data.BookId}/tax-quote?productId={data.ProductId}&date={Date(3, 1):yyyy-MM-dd}&amount=1000")).StatusCode);
        var refused = await Submit(data.Tenant, Sale(data, "SALE-0", Date(3, 1), vat16.Id, 16m, 1_000m, 160m));
        Assert.False(refused.IsSuccess);
        Assert.Contains("no tax code", refused.Message, StringComparison.OrdinalIgnoreCase);

        await Post(data.Approver, "product-tax", Classify(data, vat16.Id, Date(1, 1)));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Approver.PostAsJsonAsync(Root + "product-tax",
            Classify(data, exempt.Id, Date(1, 1)))).StatusCode);
        await Post(data.Approver, "product-tax", Classify(data, exempt.Id, Date(7, 1)));
        var quote = await Get<TaxQuoteResponse>(data.Approver,
            $"books/{data.BookId}/tax-quote?productId={data.ProductId}&date={Date(3, 1):yyyy-MM-dd}&amount=1000");
        Assert.Equal(("VAT16", 16m, 160m), (quote.Code, quote.RatePercent, quote.TaxAmount));
        Assert.Equal("EXEMPT", (await Get<TaxQuoteResponse>(data.Approver,
            $"books/{data.BookId}/tax-quote?productId={data.ProductId}&date={Date(7, 1):yyyy-MM-dd}&amount=1000")).Code);

        // The ledger checks the rate, the rounded tax, the VAT lines and the product's classification on the date.
        Assert.False((await Submit(data.Tenant, Sale(data, "SALE-1", Date(3, 1), vat16.Id, 15m, 1_000m, 150m))).IsSuccess);
        Assert.False((await Submit(data.Tenant, Sale(data, "SALE-1", Date(3, 1), vat16.Id, 16m, 1_000m, 161m))).IsSuccess);
        Assert.False((await Submit(data.Tenant, Sale(data, "SALE-1", Date(3, 1), vat16.Id, 16m, 1_000m, 160m, vatLine: 150m))).IsSuccess);
        Assert.False((await Submit(data.Tenant, Sale(data, "SALE-8", Date(8, 1), vat16.Id, 16m, 1_000m, 160m))).IsSuccess);

        var sale = Sale(data, "SALE-1", Date(3, 1), vat16.Id, 16m, 1_000m, 160m);
        var posted = await Submit(data.Tenant, sale);
        Assert.True(posted.IsSuccess, posted.Message);
        Assert.Equal(posted.Data, (await Submit(data.Tenant, sale)).Data);

        // A later rate never rewrites a posted line.
        await Post(data.Approver, $"tax-codes/{vat16.Id}/rates", new AddTaxRateRequest(Date(10, 1), 17.5m, "HalfUp"));
        var journal = await Get<JournalResponse>(data.Approver, $"journals/{posted.Data}");
        var taxed = Assert.Single(journal.Lines, line => line.TaxCode is not null);
        Assert.Equal(("4100", "VAT16", "Output", 16m, 1_000m, 160m),
            (taxed.AccountCode, taxed.TaxCode, taxed.TaxDirection, taxed.TaxRatePercent, taxed.TaxableAmount, taxed.TaxAmount));
        Assert.Equal(175m, (await Get<TaxQuoteResponse>(data.Approver,
            $"books/{data.BookId}/tax-quote?taxCodeId={vat16.Id}&date={Date(10, 1):yyyy-MM-dd}&amount=1000")).TaxAmount);

        // VAT journals belong to the ledger; the posting contract refuses them.
        Assert.False((await Submit(data.Tenant, sale with { SourceKind = "VatSettlement" })).IsSuccess);
    }

    [Fact]
    public async Task TheVatSummaryReconcilesAndSettlementsAndAdjustmentsNeedASecondPerson()
    {
        using var data = await Prepare();
        await PostFor<int>(data.Approver, $"books/{data.BookId}/tax-codes/kenya-template");
        var vat16 = (await Codes(data)).Single(code => code.Code == "VAT16").Id;
        var claimless = await Post(data.Approver, "tax-codes", new CreateTaxCodeRequest(data.BookId, "VAT16NR", "Standard, input not claimable",
            "Standard", false, "B", new DateOnly(2021, 1, 1), 16m, "HalfUp"));
        await Post(data.Approver, "product-tax", Classify(data, vat16, Date(1, 1)));

        Assert.True((await Submit(data.Tenant, Sale(data, "SALE-1", Date(3, 5), vat16, 16m, 1_000m, 160m))).IsSuccess);
        Assert.True((await Submit(data.Tenant, Purchase(data, "BILL-1", Date(3, 6), vat16, true, 500m, 80m))).IsSuccess);
        Assert.True((await Submit(data.Tenant, Purchase(data, "BILL-2", Date(3, 7), claimless, false, 100m, 16m))).IsSuccess);

        var periods = await Get<IReadOnlyList<PeriodResponse>>(data.Approver, $"books/{data.BookId}/periods");
        var march = periods.Single(period => period.Year == Year && period.Number == 3).Id;
        var summary = await Summary(data, march);
        Assert.Equal(3, summary.Rows.Count);
        Assert.Equal((160m, 80m, 16m), (summary.OutputTax, summary.InputTaxRecoverable, summary.InputTaxNotRecoverable));
        Assert.Equal((160m, 80m, 0m, 0m), (summary.OutputMovement, summary.InputMovement, summary.OutputDifference, summary.InputDifference));
        Assert.Equal((160m, 80m, 80m), (summary.OutputBalance, summary.InputBalance, summary.NetPayable));

        // Input VAT apportioned to exempt supplies leaves the control account through a reviewed adjustment.
        var accounts = (await Get<IReadOnlyList<AccountResponse>>(data.Approver, $"books/{data.BookId}/accounts")).ToDictionary(item => item.Code, item => item.Id);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsJsonAsync(Root + "vat-adjustments",
            new CreateVatAdjustmentRequest(data.BookId, "Input", false, 20m, accounts["2100"], null, Date(3, 20), "Control account"))).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsJsonAsync(Root + "vat-adjustments",
            new CreateVatAdjustmentRequest(data.BookId, "Input", false, 20m, accounts["6900"], null, Date(3, 20), "No branch"))).StatusCode);
        var adjustment = await Post(data.Preparer, "vat-adjustments",
            new CreateVatAdjustmentRequest(data.BookId, "Input", false, 20m, accounts["6900"], data.BranchA, Date(3, 20), "Apportioned to exempt sales"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsync(Root + $"vat-adjustments/{adjustment}/post", null)).StatusCode);
        await Post(data.Approver, $"vat-adjustments/{adjustment}/post", null);

        summary = await Summary(data, march);
        Assert.Equal((-20m, 60m, 0m), (summary.InputAdjustments, summary.InputMovement, summary.InputDifference));
        Assert.Equal((160m, 60m, 100m), (summary.OutputBalance, summary.InputBalance, summary.NetPayable));

        // A settlement is reviewed against the balances it was prepared from.
        var period13 = periods.Single(period => period.Year == Year && period.Number == 13).Id;
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsJsonAsync(Root + "vat-settlements",
            new PrepareVatSettlementRequest(data.BookId, period13))).StatusCode);
        var stale = await Post(data.Preparer, "vat-settlements", new PrepareVatSettlementRequest(data.BookId, march));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsJsonAsync(Root + "vat-settlements",
            new PrepareVatSettlementRequest(data.BookId, march))).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsync(Root + $"vat-settlements/{stale}/post", null)).StatusCode);
        Assert.True((await Submit(data.Tenant, Sale(data, "SALE-2", Date(3, 25), vat16, 16m, 100m, 16m))).IsSuccess);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Approver.PostAsync(Root + $"vat-settlements/{stale}/post", null)).StatusCode);
        await Post(data.Preparer, $"vat-settlements/{stale}/discard", null);

        var settlement = await Post(data.Preparer, "vat-settlements", new PrepareVatSettlementRequest(data.BookId, march));
        await Post(data.Approver, $"vat-settlements/{settlement}/post", null);
        var row = Assert.Single(await Get<IReadOnlyList<VatSettlementResponse>>(data.Approver, $"books/{data.BookId}/vat-settlements"),
            item => item.Status == "Posted");
        Assert.Equal((176m, 60m, 116m, "preparer", "approver"), (row.OutputBalance, row.InputBalance, row.NetPayable, row.CreatedBy, row.PostedBy));
        var journal = await Get<JournalResponse>(data.Approver, $"journals/{row.JournalId}");
        Assert.Equal(176m, Assert.Single(journal.Lines, line => line.AccountCode == "2200").Debit);
        Assert.Equal(60m, Assert.Single(journal.Lines, line => line.AccountCode == "1410").Credit);
        Assert.Equal(116m, Assert.Single(journal.Lines, line => line.AccountCode == "2210").Credit);

        // After settling, the summary still explains the period and both control accounts are clear.
        summary = await Summary(data, march);
        Assert.Equal(("Posted", 0m, 0m), (summary.Settlement!.Status, summary.OutputDifference, summary.InputDifference));
        var trial = await Get<TrialBalanceResponse>(data.Approver, $"books/{data.BookId}/trial-balance?from={Date(1, 1):yyyy-MM-dd}&to={Date(3, 31):yyyy-MM-dd}");
        Assert.DoesNotContain(trial.Rows, item => item.Code is "2200" or "1410" && (item.ClosingDebit != 0 || item.ClosingCredit != 0));
        Assert.Equal(116m, Assert.Single(trial.Rows, item => item.Code == "2210").ClosingCredit);
    }

    [Fact]
    public async Task TaxDataStaysInsideItsWorkspace()
    {
        using var data = await Prepare();
        await PostFor<int>(data.Approver, $"books/{data.BookId}/tax-codes/kenya-template");
        var vat16 = (await Codes(data)).Single(code => code.Code == "VAT16").Id;
        await Post(data.Approver, "product-tax", Classify(data, vat16, Date(1, 1)));
        Assert.True((await Submit(data.Tenant, Sale(data, "SALE-1", Date(3, 5), vat16, 16m, 1_000m, 160m))).IsSuccess);
        var march = (await Get<IReadOnlyList<PeriodResponse>>(data.Approver, $"books/{data.BookId}/periods")).Single(period => period.Number == 3).Id;
        var settlement = await Post(data.Preparer, "vat-settlements", new PrepareVatSettlementRequest(data.BookId, march));
        var accounts = (await Get<IReadOnlyList<AccountResponse>>(data.Approver, $"books/{data.BookId}/accounts")).ToDictionary(item => item.Code, item => item.Id);
        var adjustment = await Post(data.Preparer, "vat-adjustments",
            new CreateVatAdjustmentRequest(data.BookId, "Output", true, 5m, accounts["6900"], data.BranchA, Date(3, 20), "Under-charged output VAT"));

        var other = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(other, "Accounting");
        using var foreign = Client(other, "foreign", Accountant);
        string[] reads = ["tax-codes", "product-tax", $"vat-summary?periodId={march}", "vat-settlements", "vat-adjustments",
            $"tax-quote?taxCodeId={vat16}&date={Date(3, 1):yyyy-MM-dd}&amount=100"];

        foreach (var read in reads)
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.GetAsync(Root + $"books/{data.BookId}/{read}")).StatusCode);
        }

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.PostAsync(Root + $"books/{data.BookId}/tax-codes/kenya-template", null)).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.PutAsJsonAsync(Root + $"tax-codes/{vat16}",
            new UpdateTaxCodeRequest("Taken", false, false, null))).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.PostAsJsonAsync(Root + $"tax-codes/{vat16}/rates",
            new AddTaxRateRequest(Date(12, 1), 1m, "HalfUp"))).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.PostAsync(Root + $"tax-codes/{vat16}/confirm-kra", null)).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.PostAsJsonAsync(Root + "product-tax", Classify(data, vat16, Date(9, 1)))).StatusCode);

        foreach (var action in new[] { $"vat-settlements/{settlement}/post", $"vat-settlements/{settlement}/discard",
            $"vat-adjustments/{adjustment}/post", $"vat-adjustments/{adjustment}/discard" })
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.PostAsync(Root + action, null)).StatusCode);
        }

        // The owning workspace is untouched.
        var codes = await Codes(data);
        Assert.Equal(("Standard rate 16%", true, 1), (codes.Single(code => code.Id == vat16).Name, codes.Single(code => code.Id == vat16).IsActive,
            codes.Single(code => code.Id == vat16).Rates.Count));
        Assert.Equal("Draft", Assert.Single(await Get<IReadOnlyList<VatSettlementResponse>>(data.Approver, $"books/{data.BookId}/vat-settlements")).Status);
        Assert.Equal("Draft", Assert.Single(await Get<IReadOnlyList<VatAdjustmentResponse>>(data.Approver, $"books/{data.BookId}/vat-adjustments")).Status);
    }

    private static PostingRequest Sale(Data data, string key, DateOnly date, Guid code, decimal rate, decimal taxable, decimal tax, decimal? vatLine = null)
    {
        var vat = vatLine ?? tax;
        return new PostingRequest(data.OwnerId, "TestSale", key, date, "Synthetic taxed sale",
        [
            new PostingLine("cash-on-hand", data.BranchA, taxable + vat, 0m),
            new PostingLine("sales-standard-rated", data.BranchA, 0m, taxable, null,
                new PostingTax(TaxDirection.Output, code, rate, taxable, tax, data.ProductId)),
            new PostingLine("vat-output", null, 0m, vat)
        ]);
    }

    private static PostingRequest Purchase(Data data, string key, DateOnly date, Guid code, bool claimable, decimal taxable, decimal tax)
    {
        PostingLine[] lines = claimable
            ?
            [
                new PostingLine("bank-charges", data.BranchA, taxable, 0m, null, new PostingTax(TaxDirection.Input, code, 16m, taxable, tax)),
                new PostingLine("vat-input", null, tax, 0m),
                new PostingLine("trade-payables", null, 0m, taxable + tax)
            ]
            :
            [
                new PostingLine("bank-charges", data.BranchA, taxable + tax, 0m, null, new PostingTax(TaxDirection.Input, code, 16m, taxable, tax)),
                new PostingLine("trade-payables", null, 0m, taxable + tax)
            ];
        return new PostingRequest(data.OwnerId, "TestBill", key, date, "Synthetic taxed supplier charge", lines);
    }

    private static SetProductTaxRequest Classify(Data data, Guid code, DateOnly from)
    {
        return new SetProductTaxRequest(data.BookId, data.ProductId, code, from, "5110", "2", "BX", "U", "KE");
    }

    private static DateOnly Date(int month, int day)
    {
        return new DateOnly(Year, month, day);
    }

    private async Task<Data> Prepare()
    {
        var tenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant, "Accounting");
        using var stock = Client(tenant, "catalog-clerk", StockPermissions);
        using var reviewer = Client(tenant, "catalog-reviewer", StockPermissions);
        var owner = await StockPost(stock, "owners", new CreateLegalOwnerRequest("OWNER", "Synthetic pharmacy owner", "TEST-REG"));
        var branch = await Branch(stock, "BRA");
        await StockPost(stock, $"branches/{branch}/owner", new BindBranchOwnerRequest(owner, "Africa/Nairobi"));
        var product = await StockPost(stock, "products", new CreateProductRequest("SYN", "Synthetic product", "Retail", "each", null, "Synthetic maker", "", false,
            "Fixture master", "1", "Test use only"));
        await StockPost(reviewer, $"products/{product}/approve", new ApprovalRequest("Reviewed fixture master"));
        var preparer = Client(tenant, "preparer", Accountant);
        var approver = Client(tenant, "approver", Accountant);
        var book = await Post(approver, "books", new CreateBookRequest(owner, "MAIN", Year));
        return new Data(tenant, preparer, approver, owner, branch, product, book);
    }

    private Task<IReadOnlyList<TaxCodeResponse>> Codes(Data data)
    {
        return Get<IReadOnlyList<TaxCodeResponse>>(data.Approver, $"books/{data.BookId}/tax-codes");
    }

    private static Task<VatSummaryResponse> Summary(Data data, Guid periodId)
    {
        return Get<VatSummaryResponse>(data.Approver, $"books/{data.BookId}/vat-summary?periodId={periodId}");
    }

    private async Task<AppResponse<Guid>> Submit(Guid tenant, PostingRequest request)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IWorkspaceTenantOverride>().TenantId = tenant;
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(new SubmitPostingCommand(request));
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
        return await PostFor<Guid>(client, route, body);
    }

    private static async Task<T> PostFor<T>(HttpClient client, string route, object? body = null)
    {
        using var response = body is null ? await client.PostAsync(Root + route, null) : await client.PostAsJsonAsync(Root + route, body);
        Assert.True(response.IsSuccessStatusCode, $"{route} {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<AppResponse<T>>())!.Data!;
    }

    private static async Task<T> Get<T>(HttpClient client, string route)
    {
        using var response = await client.GetAsync(Root + route);
        Assert.True(response.IsSuccessStatusCode, $"{route} {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<AppResponse<T>>())!.Data!;
    }

    private sealed record Data(Guid Tenant, HttpClient Preparer, HttpClient Approver, Guid OwnerId, Guid BranchA, Guid ProductId, Guid BookId)
        : IDisposable
    {
        public void Dispose()
        {
            Preparer.Dispose();
            Approver.Dispose();
        }
    }
}
