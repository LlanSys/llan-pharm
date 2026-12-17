using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using LP.Application.Features.Accounting.Assets;
using LP.Domain.Shared.Contracts.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Assets.Dtos;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using LP.SharedKernel.Features.Accounting.Tax.Dtos;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.Tests.Integration.TestFixtures;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace LP.Tests.Integration.Features.Accounting;

/// <summary>
/// The fixed asset register, monthly depreciation and disposal (M13.8). The books start last year, so that every month of it has
/// ended whenever the tests run.
/// </summary>
[Collection("Starter API")]
public sealed class AccountingFixedAssetTests(LlanPharmWebApplicationFactory factory)
{
    private const string Root = "/api/v1/accounting/";
    private const string Accountant = "accounting.view,accounting.configure,accounting.prepare_journals,accounting.post_journals,"
        + "accounting.manage_periods,accounting.prepare_assets,accounting.post_assets";

    private static readonly int Year = TimeProvider.System.GetUtcNow().Year - 1;

    private static DateOnly Today => DateOnly.FromDateTime(TimeProvider.System.GetUtcNow().UtcDateTime);

    [Fact]
    public async Task EachEndedMonthIsChargedOnceAndALateAssetIsCaughtUpInTheOpenMonths()
    {
        using var data = await Prepare();
        await Buy(data, "1510", data.BranchA, 48_000m);
        await Buy(data, "1520", data.BranchB, 3_600m);
        var shelving = await Post(data.Preparer, "fixed-assets", Asset(data, "1510", data.BranchA, "FIT-1", 48_000m, 48));

        // A draft does not depreciate, and the person who prepared it cannot approve it.
        Assert.Empty((await Depreciation(data)).Due);
        Assert.Contains("someone other than", await Refused(data.Preparer, $"fixed-assets/{shelving}/approve", null), StringComparison.Ordinal);
        await Post(data.Accountant, $"fixed-assets/{shelving}/approve", null);

        var due = (await Depreciation(data)).Due;
        Assert.Equal(12, due.Count);
        Assert.All(due, month => Assert.Equal(1_000m, month.Amount));

        var january = await Period(data, 1);
        Assert.Contains("1,000.00 is due on 1 asset(s)", Check(await Checklist(data, january), "Depreciation is posted").Detail, StringComparison.Ordinal);
        Assert.Equal(new DepreciationPostedResponse(12, 12_000m), await Run(data));
        Assert.Equal(new DepreciationPostedResponse(0, 0m), await Run(data));

        // The cold-chain asset is bought and not yet registered, so the register and the ledger differ until it is.
        Assert.Equal(CloseCheckStatuses.Passed, Check(await Checklist(data, january), "Depreciation is posted").Status);
        Assert.Contains("1520", Check(await Checklist(data, january), "Fixed assets agree with the ledger").Detail, StringComparison.Ordinal);
        var fridge = await Register(data, Asset(data, "1520", data.BranchB, "COLD-1", 3_600m, 36));
        await Post(data.Accountant, $"periods/{january}/close-override", new CloseOverrideRequest("Charge January with February"));

        // January is closed, so February takes both months.
        due = (await Depreciation(data)).Due;
        Assert.Equal(new DepreciationDueResponse(Date(2, 1), 1, 200m), due[0]);
        Assert.Equal(new DepreciationPostedResponse(11, 1_200m), await Run(data));
        var runs = (await Depreciation(data)).Runs;
        Assert.Equal(23, runs.Count);
        Assert.Equal([2, 1], runs.Where(run => run.Month == Date(2, 1)).Select(run => run.Number));

        var charges = await Get<IReadOnlyList<AssetChargeResponse>>(data.Accountant, $"fixed-assets/{fridge}/charges");
        Assert.Equal(1_200m, charges.Sum(charge => charge.Amount));
        var journal = await Get<JournalResponse>(data.Accountant, $"journals/{charges[^1].JournalId}");
        Assert.Equal(Date(3, 1).AddDays(-1), journal.Summary.TransactionDate);
        Assert.Equal([("6160", 200m, 0m), ("1590", 0m, 200m)], journal.Lines.Select(line => (line.AccountCode, line.Debit, line.Credit)));
        Assert.All(journal.Lines, line => Assert.Equal(data.BranchB, line.BranchId));

        var row = Assert.Single(await Assets(data), item => item.Id == fridge);
        Assert.Equal((100m, 1_200m, 2_400m, Date(12, 31)), (row.MonthlyDepreciation, row.AccumulatedDepreciation, row.CarryingAmount, row.DepreciatedTo));
        await Agrees(data, Date(1, 31));
        await Agrees(data, Date(3, 10));
        await Agrees(data, Date(12, 31));
    }

    [Fact]
    public async Task TheScheduledJobChargesABookOnceADay()
    {
        using var data = await Prepare();
        await Register(data, Asset(data, "1510", data.BranchA, "FIT-1", 48_000m, 48));
        Assert.Equal(new DepreciationSweepResponse(12, 0), (await Send(data, new ProcessDepreciationCommand())).Data);

        // Another asset waits for the next day's job, or for someone to run it now.
        await Register(data, Asset(data, "1530", data.BranchA, "IT-1", 3_600m, 36));
        Assert.Equal(new DepreciationSweepResponse(0, 0), (await Send(data, new ProcessDepreciationCommand())).Data);
        Assert.Equal(new DepreciationPostedResponse(12, 1_200m), await Run(data));
    }

    [Fact]
    public async Task ASalePostsItsVatAndGainAndAWriteOffCatchesUpDepreciationFirst()
    {
        using var data = await Prepare();
        await Buy(data, "1510", data.BranchA, 48_000m);
        await Buy(data, "1530", data.BranchB, 3_600m);
        var shelving = await Register(data, Asset(data, "1510", data.BranchA, "FIT-1", 48_000m, 48));
        var computer = await Register(data, Asset(data, "1530", data.BranchB, "IT-1", 3_600m, 36));

        // No run has happened yet: January and February are charged by the write-off itself.
        var writeOff = new CreateAssetDisposalRequest(computer, "WriteOff", Date(3, 15), "Burnt out in a power surge", 0m, null, null, null, null);
        var scrapped = await Post(data.Preparer, "asset-disposals", writeOff);

        var preview = Assert.Single(await Disposals(data));
        Assert.Equal(("Draft", 200m, 3_400m, -3_400m), (preview.Status, preview.DepreciationAdjustment, preview.CarryingAmount, preview.GainOrLoss));
        Assert.Contains("already waiting", await Refused(data.Accountant, "asset-disposals", writeOff), StringComparison.Ordinal);
        Assert.Contains("asset disposal(s)", Check(await Checklist(data, await Period(data, 3)), "No drafts are waiting").Detail, StringComparison.Ordinal);
        Assert.Contains("someone other than", await Refused(data.Preparer, $"asset-disposals/{scrapped}/post", null), StringComparison.Ordinal);
        await Post(data.Accountant, $"asset-disposals/{scrapped}/post", null);
        Assert.Equal(new DepreciationPostedResponse(12, 12_000m), await Run(data));

        // Depreciation is posted for December, so the sale cannot be dated before it.
        await PostFor<int>(data.Accountant, $"books/{data.BookId}/tax-codes/kenya-template");
        var vat16 = (await Get<IReadOnlyList<TaxCodeResponse>>(data.Accountant, $"books/{data.BookId}/tax-codes")).Single(code => code.Code == "VAT16").Id;
        var sale = new CreateAssetDisposalRequest(shelving, "Sale", Date(11, 30), "Shop refit", 40_000m, vat16, data.Accounts["1130"], null, "EFT-1");
        Assert.Contains($"{Year}-12-01", await Refused(data.Preparer, "asset-disposals", sale), StringComparison.Ordinal);
        var sold = await Post(data.Preparer, "asset-disposals", sale with { DisposalDate = Date(12, 20) });
        await Post(data.Accountant, $"asset-disposals/{sold}/post", null);
        Assert.Contains("draft", await Refused(data.Accountant, $"asset-disposals/{sold}/post", null), StringComparison.Ordinal);

        // December's charge is taken back: it left in December with eleven months charged.
        var row = Assert.Single(await Disposals(data), item => item.Id == sold);
        Assert.Equal((-1_000m, 37_000m, 6_400m, 3_000m), (row.DepreciationAdjustment, row.CarryingAmount, row.TaxAmount, row.GainOrLoss));
        var lines = (await Get<JournalResponse>(data.Accountant, $"journals/{row.JournalId}")).Lines;

        decimal Net(string code)
        {
            return lines.Where(line => line.AccountCode == code).Sum(line => line.Debit - line.Credit);
        }

        Assert.Equal((46_400m, -48_000m, 12_000m, -1_000m, -3_000m, -6_400m),
            (Net("1130"), Net("1510"), Net("1590"), Net("6160"), Net("4910"), Net("2200")));

        var vat = await Get<VatSummaryResponse>(data.Accountant, $"books/{data.BookId}/vat-summary?periodId={await Period(data, 12)}");
        Assert.Equal((6_400m, 0m), (vat.OutputTax, vat.OutputDifference));

        // Nothing is left on the register or in the asset accounts, and nothing more is due.
        Assert.Empty((await Depreciation(data)).Due);
        Assert.Empty(await Agrees(data, Date(12, 31)));
        Assert.NotEmpty(await Agrees(data, Date(11, 30)));
    }

    [Fact]
    public async Task ACorrectionTakesBackDepreciationAndFreesTheCodeForTheRightFigures()
    {
        using var data = await Prepare();
        await Buy(data, "1510", data.BranchA, 2_400m);
        var wrong = await Register(data, Asset(data, "1510", data.BranchA, "FIT-1", 2_400m, 24));
        await Run(data);
        Assert.Contains("already used", await Refused(data.Preparer, "fixed-assets", Asset(data, "1510", data.BranchA, "fit-1", 2_400m, 12)), StringComparison.Ordinal);

        var correction = await Post(data.Preparer, "asset-disposals",
            new CreateAssetDisposalRequest(wrong, "Correction", Date(12, 31), "The life is twelve months", 0m, null, null, null, null));

        await Post(data.Accountant, $"asset-disposals/{correction}/post", null);
        var row = Assert.Single(await Disposals(data));
        Assert.Equal((-1_200m, 0m), (row.DepreciationAdjustment, row.GainOrLoss));
        var lines = (await Get<JournalResponse>(data.Accountant, $"journals/{row.JournalId}")).Lines;
        Assert.Equal([("1590", 1_200m, 0m), ("6160", 0m, 1_200m)], lines.Select(line => (line.AccountCode, line.Debit, line.Credit)));

        // The cost never left the ledger, so it waits for the asset to be registered again.
        var gap = Assert.Single((await Agreement(data, Date(12, 31))).Rows, item => item.Difference != 0m);
        Assert.Equal(("Cost", 0m, 2_400m), (gap.Kind, gap.RegisterBalance, gap.LedgerBalance));
        await Register(data, Asset(data, "1510", data.BranchA, "FIT-1", 2_400m, 12));
        Assert.Equal(new DepreciationPostedResponse(12, 2_400m), await Run(data));
        await Agrees(data, Date(6, 30));
        await Agrees(data, Date(12, 31));

        // Corrected before its first charge: nothing posts.
        await Post(data.Accountant, $"books/{data.BookId}/fiscal-years", new OpenFiscalYearRequest(Today.Year));
        var unused = await Register(data, Asset(data, "1510", data.BranchA, "FIT-2", 500m, 10) with { AcquisitionDate = Today, InServiceDate = Today });
        var never = await Post(data.Preparer, "asset-disposals",
            new CreateAssetDisposalRequest(unused, "Correction", Today, "Entered twice", 0m, null, null, null, null));

        await Post(data.Accountant, $"asset-disposals/{never}/post", null);
        Assert.Null(Assert.Single(await Disposals(data), item => item.Id == never).JournalId);
    }

    [Fact]
    public async Task EarlierUseNeedsItsDepreciationAndOtherPeopleAndWorkspacesAreRefused()
    {
        using var data = await Prepare();
        var before = Date(1, 1).AddDays(-1);
        var acquired = new DateOnly(Year - 1, 1, 5);
        var old = Asset(data, "1510", data.BranchA, "OLD-1", 24_000m, 24) with { AcquisitionDate = acquired, InServiceDate = acquired };
        Assert.Contains($"up to {Year - 1}-12-31", await Refused(data.Preparer, "fixed-assets", old), StringComparison.Ordinal);
        Assert.Contains("cost less the residual", await Refused(data.Preparer, "fixed-assets",
            old with { OpeningDepreciation = 25_000m, OpeningThrough = before }), StringComparison.Ordinal);

        var asset = await Register(data, old with { OpeningDepreciation = 12_000m, OpeningThrough = before });
        Assert.Equal(new DepreciationPostedResponse(12, 12_000m), await Run(data));
        Assert.Equal(0m, Assert.Single(await Assets(data)).CarryingAmount);

        // Stock, accumulated depreciation, heading and expense accounts cannot hold the cost of an asset.
        foreach (var account in new[] { "1310", "1590", "1500", "6160" })
        {
            Assert.Contains("active asset account", await Refused(data.Preparer, "asset-categories",
                new CreateAssetCategoryRequest(data.BookId, "Wrong " + account, data.Accounts[account], 60)), StringComparison.Ordinal);
        }

        // A closed period refuses a disposal: a person dates it, so it is not moved to a later one.
        await Post(data.Accountant, $"periods/{await Period(data, 12)}/close-override", new CloseOverrideRequest("Closed early for the test"));
        var writeOff = new CreateAssetDisposalRequest(asset, "WriteOff", Date(12, 31), "Scrapped", 0m, null, null, null, null);
        Assert.Contains("is closed", await Refused(data.Preparer, "asset-disposals", writeOff), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.BadRequest, (await data.Preparer.PostAsJsonAsync(Root + "asset-disposals", writeOff with { Kind = "2" })).StatusCode);

        using var viewer = Client(data.Tenant, "viewer", "accounting.view");
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsync(Root + $"books/{data.BookId}/depreciation/run", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsJsonAsync(Root + "fixed-assets", old)).StatusCode);

        var foreignTenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(foreignTenant, "Accounting");
        using var foreign = Client(foreignTenant, "foreign", Accountant);
        await Refused(foreign, $"books/{data.BookId}/depreciation/run", null);
        await Refused(foreign, "asset-disposals", writeOff);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.GetAsync(Root + $"books/{data.BookId}/fixed-assets")).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.GetAsync(Root + $"fixed-assets/{asset}/charges")).StatusCode);
    }

    private async Task<Data> Prepare()
    {
        var tenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant, "Accounting");
        using var setup = Client(tenant, "setup", "branches.view,branches.manage,stock.view,stock.manage");
        var owner = await OperationsPost(setup, "stock/owners", new CreateLegalOwnerRequest("OWNER", "Synthetic pharmacy owner", "TEST-REG"));
        var branchA = await Branch(setup, "BRA");
        var branchB = await Branch(setup, "BRB");
        await OperationsPost(setup, $"stock/branches/{branchA}/owner", new BindBranchOwnerRequest(owner, "Africa/Nairobi"));
        await OperationsPost(setup, $"stock/branches/{branchB}/owner", new BindBranchOwnerRequest(owner, "Africa/Nairobi"));
        var accountant = Client(tenant, "accountant", Accountant + ",accounting.override_close");
        var book = await Post(accountant, "books", new CreateBookRequest(owner, "MAIN", Year));
        var accounts = (await Get<IReadOnlyList<AccountResponse>>(accountant, $"books/{book}/accounts")).ToDictionary(item => item.Code, item => item.Id);
        Assert.Equal(3, await PostFor<int>(accountant, $"books/{book}/asset-categories/template"));
        Assert.Equal(0, await PostFor<int>(accountant, $"books/{book}/asset-categories/template"));
        var categories = await Get<IReadOnlyList<AssetCategoryResponse>>(accountant, $"books/{book}/asset-categories");
        return new Data(tenant, Client(tenant, "preparer", Accountant), accountant, branchA, branchB, book, accounts,
            categories.ToDictionary(item => item.AssetAccount[..4], item => item.Id));
    }

    private static CreateFixedAssetRequest Asset(Data data, string account, Guid branch, string code, decimal cost, int life)
    {
        return new CreateFixedAssetRequest(data.BookId, data.Categories[account], branch, code, "Synthetic " + code, null, null, Date(1, 10), Date(1, 10), cost,
            0m, life, 0m, null);
    }

    private static async Task<Guid> Register(Data data, CreateFixedAssetRequest request)
    {
        var id = await Post(data.Preparer, "fixed-assets", request);
        await Post(data.Accountant, $"fixed-assets/{id}/approve", null);
        return id;
    }

    /// <summary>The purchase itself, as any bill, payment or opening balance would post it.</summary>
    private static async Task Buy(Data data, string account, Guid branch, decimal amount)
    {
        var id = await Post(data.Preparer, "journals", new CreateJournalRequest(data.BookId, "Manual", Date(1, 10), false, "Synthetic purchase",
            [new JournalLineRequest(data.Accounts[account], branch, amount, 0m, null), new JournalLineRequest(data.Accounts["1130"], null, 0m, amount, null)]));

        await Post(data.Accountant, $"journals/{id}/post", null);
    }

    private static Task<DepreciationPostedResponse> Run(Data data)
    {
        return PostFor<DepreciationPostedResponse>(data.Accountant, $"books/{data.BookId}/depreciation/run");
    }

    private static Task<DepreciationResponse> Depreciation(Data data)
    {
        return Get<DepreciationResponse>(data.Accountant, $"books/{data.BookId}/depreciation");
    }

    private static Task<IReadOnlyList<FixedAssetResponse>> Assets(Data data)
    {
        return Get<IReadOnlyList<FixedAssetResponse>>(data.Accountant, $"books/{data.BookId}/fixed-assets");
    }

    private static Task<IReadOnlyList<AssetDisposalResponse>> Disposals(Data data)
    {
        return Get<IReadOnlyList<AssetDisposalResponse>>(data.Accountant, $"books/{data.BookId}/asset-disposals");
    }

    private static Task<AssetReconciliationResponse> Agreement(Data data, DateOnly asAt)
    {
        return Get<AssetReconciliationResponse>(data.Accountant, $"books/{data.BookId}/asset-reconciliation?asAt={asAt:yyyy-MM-dd}");
    }

    private static async Task<IReadOnlyList<AssetReconciliationRow>> Agrees(Data data, DateOnly asAt)
    {
        var rows = (await Agreement(data, asAt)).Rows;
        Assert.All(rows, row => Assert.Equal(0m, row.Difference));
        return rows;
    }

    private static CloseCheckResponse Check(CloseChecklistResponse checklist, string title)
    {
        return Assert.Single(checklist.Checks, check => check.Title == title);
    }

    private static DateOnly Date(int month, int day)
    {
        return new DateOnly(Year, month, day);
    }

    private static async Task<Guid> Period(Data data, int number)
    {
        var periods = await Get<IReadOnlyList<PeriodResponse>>(data.Accountant, $"books/{data.BookId}/periods");
        return periods.Single(period => period.Year == Year && period.Number == number).Id;
    }

    private static Task<CloseChecklistResponse> Checklist(Data data, Guid period)
    {
        return Get<CloseChecklistResponse>(data.Accountant, $"periods/{period}/close-checklist");
    }

    private async Task<T> Send<T>(Data data, IRequest<T> request)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IWorkspaceTenantOverride>().TenantId = data.Tenant;
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(request);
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

    private static async Task<Guid> OperationsPost(HttpClient client, string route, object body)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/operations/" + route, body);
        Assert.True(response.IsSuccessStatusCode, $"{route} {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<AppResponse<Guid>>())!.Data;
    }

    private static async Task<Guid> Post(HttpClient client, string route, object? body)
    {
        using var response = body is null ? await client.PostAsync(Root + route, null) : await client.PostAsJsonAsync(Root + route, body);
        Assert.True(response.IsSuccessStatusCode, $"{route} {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<AppResponse<Guid>>())!.Data;
    }

    private static async Task<T> PostFor<T>(HttpClient client, string route)
    {
        using var response = await client.PostAsync(Root + route, null);
        Assert.True(response.IsSuccessStatusCode, $"{route} {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<AppResponse<T>>())!.Data!;
    }

    /// <summary>Expects a business refusal and returns what it says.</summary>
    private static async Task<string> Refused(HttpClient client, string route, object? body)
    {
        using var response = body is null ? await client.PostAsync(Root + route, null) : await client.PostAsJsonAsync(Root + route, body);
        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.UnprocessableEntity, $"{route} {response.StatusCode}: {content}");
        return content;
    }

    private static async Task<T> Get<T>(HttpClient client, string route)
    {
        using var response = await client.GetAsync(Root + route);
        Assert.True(response.IsSuccessStatusCode, $"{route} {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<AppResponse<T>>())!.Data!;
    }

    private sealed record Data(Guid Tenant, HttpClient Preparer, HttpClient Accountant, Guid BranchA, Guid BranchB, Guid BookId,
        Dictionary<string, Guid> Accounts, Dictionary<string, Guid> Categories) : IDisposable
    {
        public void Dispose()
        {
            Preparer.Dispose();
            Accountant.Dispose();
        }
    }
}
