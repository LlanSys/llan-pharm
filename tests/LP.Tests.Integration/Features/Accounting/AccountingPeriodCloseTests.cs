using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using LP.Application.Features.Accounting.Posting;
using LP.Application.Features.Accounting.Receivables;
using LP.Domain.Shared.Contracts.Common;
using LP.Persistence.Features.Accounting.DataContext;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Cash.Dtos;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.Tests.Integration.TestFixtures;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LP.Tests.Integration.Features.Accounting;

/// <summary>
/// Period close with its checklist and override, the year-end close, and the profit and loss and balance sheet (M13.7). The books
/// start last year, so that every period of it has ended whenever the tests run.
/// </summary>
[Collection("Starter API")]
public sealed class AccountingPeriodCloseTests(LlanPharmWebApplicationFactory factory)
{
    private const string Root = "/api/v1/accounting/";
    private const string Accountant =
        "accounting.view,accounting.configure,accounting.prepare_journals,accounting.post_journals,accounting.manage_periods";

    private const string Controller = Accountant + ",accounting.override_close,accounting.close_year";
    private static readonly int Year = TimeProvider.System.GetUtcNow().Year - 1;

    [Fact]
    public async Task AFailedCheckStopsTheCloseUntilItIsPutRightOrOverriddenWithAKeptReason()
    {
        using var data = await Prepare();
        var draft = await Post(data.Preparer, "journals", Rent(data, Date(1, 20), 40m));
        var january = await Period(data, Year, 1);
        var february = await Period(data, Year, 2);

        Assert.Contains("1 journal(s)", await Refused(data.Accountant, $"periods/{january}/close", null), StringComparison.Ordinal);
        Assert.Contains($"{Year}-01", await Refused(data.Accountant, $"periods/{february}/close", null), StringComparison.Ordinal);

        // Overriding is a separate permission, and it needs a reason.
        var reason = new CloseOverrideRequest("Owner agreed to post the rent next month");
        Assert.Equal(HttpStatusCode.Forbidden, (await data.Accountant.PostAsJsonAsync(Root + $"periods/{january}/close-override", reason)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await data.Controller.PostAsJsonAsync(Root + $"periods/{january}/close-override", new CloseOverrideRequest(" "))).StatusCode);

        await Post(data.Controller, $"periods/{january}/close-override", reason);
        await Post(data.Accountant, $"periods/{january}/reopen", new ReopenPeriodRequest("Rent must be in January"));
        await Post(data.Accountant, $"journals/{draft}/post", null);
        await Post(data.Accountant, $"periods/{january}/close", null);

        var history = await Get<IReadOnlyList<PeriodEventResponse>>(data.Accountant, $"periods/{january}/history");
        Assert.Equal(["Closed", "Reopened", "Closed"], history.Select(item => item.Kind));
        Assert.Null(history[0].Reason);
        Assert.Empty(history[0].Exceptions);
        Assert.Equal("Rent must be in January", history[1].Reason);
        Assert.Equal(reason.Reason, history[2].Reason);
        Assert.Contains("1 journal(s)", Assert.Single(history[2].Exceptions), StringComparison.Ordinal);

        // A period that is still running cannot close, whatever the reason.
        await Post(data.Accountant, $"books/{data.BookId}/fiscal-years", new OpenFiscalYearRequest(Year + 1));
        var last = await Period(data, Year + 1, 12);
        Assert.Contains("runs until", await Refused(data.Controller, $"periods/{last}/close-override", reason), StringComparison.Ordinal);
        Assert.Contains("fiscal year", await Refused(data.Controller, $"periods/{await Period(data, Year, 13)}/close-override", reason), StringComparison.Ordinal);

        var foreignTenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(foreignTenant, "Accounting");
        using var foreign = Client(foreignTenant, "foreign", Controller);
        await Refused(foreign, $"periods/{february}/close", null);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.GetAsync(Root + $"periods/{january}/history")).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.GetAsync(Root + $"periods/{february}/close-checklist")).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await foreign.GetAsync(Root + $"books/{data.BookId}/profit-and-loss?year={Year}&period=1")).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await foreign.GetAsync(Root + $"books/{data.BookId}/balance-sheet?asAt={Date(1, 31):yyyy-MM-dd}")).StatusCode);
    }

    [Fact]
    public async Task RefusedSalesAndUnreconciledBanksAreNamedInTheChecklistAndTheReportCutoff()
    {
        using var data = await Prepare();
        var january = await Period(data, Year, 1);
        Assert.True((await Checklist(data, january)).IsReady);

        // The customer does not exist, so the ledger refuses the sale and keeps it for repair.
        var sale = new SalePosting(data.OwnerId, data.BranchA, "SALE-1", "SALE-1", Date(1, 10), TimeProvider.System.GetUtcNow(),
            [new SaleLine("Synthetic medicine", true, 500m, Guid.CreateVersion7(), 0m, 0m)], [], [new SaleCharge(Guid.CreateVersion7(), 500m)]);

        Assert.True((await Send(data, new SubmitSaleCommand(sale))).IsSuccess);

        await PostJournal(data, Rent(data, Date(1, 20), 40m));
        await Post(data.Accountant, "cash-accounts", new CreateCashAccountRequest(data.BookId, data.Accounts["1130"], null, "Bank", "Main bank account", null, null));

        var checklist = await Checklist(data, january);
        Assert.False(checklist.IsReady);
        Assert.True(checklist.CanOverride);
        var failed = checklist.Checks.Where(check => check.Status == CloseCheckStatuses.Failed).ToArray();
        Assert.Equal(2, failed.Length);
        Assert.Contains("See Stock Postings and Sales And Settlements", failed[0].Detail, StringComparison.Ordinal);
        Assert.Contains("Main bank account has no statement", failed[1].Detail, StringComparison.Ordinal);

        // AT-FIN-08: every report says what it does not hold, but only up to its own end.
        var profit = await Profit(data, 1);
        Assert.Equal(1, profit.Cutoff.PendingPostings + profit.Cutoff.FailedPostings);
        Assert.Contains($"{Year}-01", profit.Cutoff.OpenPeriods);
        Assert.Equal(1, (await Balance(data, Date(1, 10))).Cutoff.PendingPostings + (await Balance(data, Date(1, 10))).Cutoff.FailedPostings);
        var before = (await Balance(data, Date(1, 9))).Cutoff;
        Assert.Equal(0, before.PendingPostings + before.FailedPostings);
    }

    [Fact]
    public async Task ClosingTheYearMovesProfitToRetainedEarningsByBranchAndLocksItForGood()
    {
        using var data = await Prepare();
        await PostJournal(data, new CreateJournalRequest(data.BookId, "Opening", Date(1, 1), false, "Capital",
            [Line(data, "1130", null, 50_000m, 0m), Line(data, "3100", null, 0m, 50_000m)]));

        await PostJournal(data, Two(data, Date(1, 15), "1130", null, "4300", data.BranchA, 9_000m));
        await PostJournal(data, Two(data, Date(2, 10), "5500", data.BranchA, "1130", null, 2_000m));
        await PostJournal(data, Two(data, Date(2, 11), "6100", data.BranchB, "1130", null, 3_000m));
        await PostJournal(data, Two(data, Date(2, 12), "1130", null, "4900", null, 500m));

        var february = await Profit(data, 2);
        Assert.Equal(new ProfitFigures(500m, 9_000m, 9_500m, 0m), february.Income);
        Assert.Equal(new ProfitFigures(2_000m, 0m, 2_000m, 0m), february.CostOfSales);
        Assert.Equal(new ProfitFigures(-1_500m, 9_000m, 7_500m, 0m), february.GrossProfit);
        Assert.Equal(new ProfitFigures(-4_500m, 9_000m, 4_500m, 0m), february.NetProfit);

        var branchA = await Profit(data, 2, data.BranchA);
        Assert.Equal(7_000m, branchA.NetProfit.YearToDate);
        Assert.Equal(500m, branchA.NotInBranch!.YearToDate);

        var adjustments = await Period(data, Year, 13);
        var early = await Checklist(data, adjustments);
        Assert.False(early.CanOverride);
        Assert.Equal(4_500m, early.YearProfit);
        Assert.Contains("Close first", await Refused(data.Controller, $"books/{data.BookId}/fiscal-years/{Year}/close", null), StringComparison.Ordinal);

        foreach (var number in Enumerable.Range(1, 12))
        {
            await Post(data.Accountant, $"periods/{await Period(data, Year, number)}/close", null);
        }

        // An accountant's year-end adjustment still posts into period 13.
        await PostJournal(data, new CreateJournalRequest(data.BookId, "Manual", Date(12, 31), true, "Depreciation",
            [Line(data, "6160", data.BranchB, 100m, 0m), Line(data, "1590", data.BranchB, 0m, 100m)]));

        var open = await Balance(data, Date(12, 31));
        Assert.Equal(0m, open.Totals.Difference);
        Assert.Equal(4_400m, open.Rows.Single(row => row.AccountId is null).Amount);

        Assert.Equal(HttpStatusCode.Forbidden, (await data.Accountant.PostAsync(Root + $"books/{data.BookId}/fiscal-years/{Year}/close", null)).StatusCode);
        await Post(data.Controller, $"books/{data.BookId}/fiscal-years/{Year}/close", null);
        Assert.Contains("already closed", await Refused(data.Controller, $"books/{data.BookId}/fiscal-years/{Year}/close", null), StringComparison.Ordinal);

        // The closing journal empties income and expenses, keeps each branch in balance, and changes no report of the year.
        var closing = (await Get<LedgerPage<JournalSummaryResponse>>(data.Accountant, $"books/{data.BookId}/journals")).Items
            .Single(item => item.SourceKind == "YearEndClose");

        var lines = (await Get<JournalResponse>(data.Accountant, $"journals/{closing.Id}")).Lines;
        Assert.All(lines.GroupBy(line => line.BranchId), branch => Assert.Equal(branch.Sum(line => line.Debit), branch.Sum(line => line.Credit)));
        Assert.Equal(7_000m, lines.Single(line => line.AccountCode == "3200" && line.BranchId == data.BranchA).Credit);
        Assert.Equal(3_100m, lines.Single(line => line.AccountCode == "3200" && line.BranchId == data.BranchB).Debit);

        var closed = await Balance(data, Date(12, 31));
        Assert.Equal(open.Totals, closed.Totals);
        Assert.Equal(4_400m, closed.Rows.Single(row => row.Code == "3200").Amount);
        Assert.DoesNotContain(closed.Rows, row => row.AccountId is null);
        Assert.Empty(closed.Cutoff.OpenPeriods);
        Assert.Equal(4_400m, (await Profit(data, 13)).NetProfit.YearToDate);

        var range = $"books/{data.BookId}/trial-balance?from={Date(1, 1):yyyy-MM-dd}&to={Date(12, 31):yyyy-MM-dd}";
        var after = await Get<TrialBalanceResponse>(data.Accountant, range);
        Assert.Equal(0m, after.Rows.Where(row => row.Code == "4300").Sum(row => row.ClosingCredit));
        var before = await Get<TrialBalanceResponse>(data.Accountant, range + "&beforeClose=true");
        Assert.Equal(9_000m, before.Rows.Single(row => row.Code == "4300").ClosingCredit);
        Assert.Equal(before.TotalClosingDebit, before.TotalClosingCredit);

        // Locked means locked: no reopening, reversal or new work, and the next year opened for whatever arrives late.
        var reopen = new ReopenPeriodRequest("Too late");
        Assert.Contains("locked", await Refused(data.Controller, $"periods/{adjustments}/reopen", reopen), StringComparison.Ordinal);
        await Refused(data.Controller, $"journals/{closing.Id}/reverse", new ReverseJournalRequest(new DateOnly(Year + 1, 1, 5), "Undo"));
        await Refused(data.Accountant, $"books/{data.BookId}/fiscal-years", new OpenFiscalYearRequest(Year - 1));
        Assert.Equal(13, (await Periods(data)).Count(period => period.Year == Year && period.Status == "Locked"));

        var late = await Send(data, new SubmitPostingCommand(new PostingRequest(data.OwnerId, "TestSale", "LATE-1", Date(12, 30), "Late branch sale",
            [new PostingLine("cash-on-hand", data.BranchA, 100m, 0m, null), new PostingLine("sales-exempt", data.BranchA, 0m, 100m, null)])));

        Assert.True(late.IsSuccess, late.Message);
        var lateJournal = (await Get<JournalResponse>(data.Accountant, $"journals/{late.Data}")).Summary;
        Assert.True(lateJournal.IsLate);
        Assert.Equal(new DateOnly(Year + 1, 1, 1), lateJournal.PostingDate);

        // The new year starts from zero, with last year beside it.
        var next = await Profit(data, 1, null, Year + 1);
        Assert.Equal(100m, next.NetProfit.YearToDate);
        Assert.Equal(9_000m, next.NetProfit.PreviousYearToDate);
        Assert.Equal(1, next.Cutoff.LateJournals);
        Assert.Equal(0m, (await Balance(data, new DateOnly(Year + 1, 1, 31))).Totals.Difference);
    }

    [Fact]
    public async Task TheDatabaseItselfProtectsClosedPeriodsLockedPeriodsAndTheirHistory()
    {
        using var data = await Prepare();
        var draft = await Post(data.Preparer, "journals", Rent(data, Date(2, 1), 40m));
        var january = await Period(data, Year, 1);
        await Post(data.Accountant, $"periods/{january}/close", null);
        await using var scope = factory.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IWorkspaceTenantOverride>().TenantId = data.Tenant;
        var db = scope.ServiceProvider.GetRequiredService<AccountingDBContext>();

        var posted = await Assert.ThrowsAnyAsync<Exception>(() => db.Database.ExecuteSqlRawAsync(
            """
            UPDATE accounting."Journal" SET "Status" = 'Posted', "Number" = 999, "PeriodId" = {0}, "PostingDate" = "TransactionDate",
                "PostedBy" = 'test', "PostedAt" = now() WHERE "Id" = {1}
            """, january, draft));

        Assert.Contains("not open", posted.Message, StringComparison.Ordinal);

        var history = await Assert.ThrowsAnyAsync<Exception>(() => db.Database.ExecuteSqlRawAsync(
            "UPDATE accounting.\"PeriodEvent\" SET \"Kind\" = 'Closed' WHERE \"PeriodId\" = {0}", january));

        Assert.Contains("cannot change", history.Message, StringComparison.Ordinal);

        await db.Database.ExecuteSqlRawAsync("UPDATE accounting.\"FiscalPeriod\" SET \"Status\" = 'Locked' WHERE \"Id\" = {0}", january);
        var locked = await Assert.ThrowsAnyAsync<Exception>(() => db.Database.ExecuteSqlRawAsync(
            "UPDATE accounting.\"FiscalPeriod\" SET \"Status\" = 'Open' WHERE \"Id\" = {0}", january));

        Assert.Contains("locked", locked.Message, StringComparison.Ordinal);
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
        var accountant = Client(tenant, "accountant", Accountant);
        var book = await Post(accountant, "books", new CreateBookRequest(owner, "MAIN", Year));
        var accounts = (await Get<IReadOnlyList<AccountResponse>>(accountant, $"books/{book}/accounts")).ToDictionary(item => item.Code, item => item.Id);
        return new Data(tenant, Client(tenant, "preparer", Accountant), accountant, Client(tenant, "controller", Controller), owner, branchA, branchB, book,
            accounts);
    }

    private static CreateJournalRequest Rent(Data data, DateOnly date, decimal amount)
    {
        return Two(data, date, "6100", data.BranchA, "1130", null, amount);
    }

    private static CreateJournalRequest Two(Data data, DateOnly date, string debit, Guid? debitBranch, string credit, Guid? creditBranch, decimal amount)
    {
        return new CreateJournalRequest(data.BookId, "Manual", date, false, "Synthetic entry",
            [Line(data, debit, debitBranch, amount, 0m), Line(data, credit, creditBranch, 0m, amount)]);
    }

    private static JournalLineRequest Line(Data data, string account, Guid? branch, decimal debit, decimal credit)
    {
        return new JournalLineRequest(data.Accounts[account], branch, debit, credit, null);
    }

    private static async Task PostJournal(Data data, CreateJournalRequest request)
    {
        var id = await Post(data.Preparer, "journals", request);
        await Post(data.Accountant, $"journals/{id}/post", null);
    }

    private static DateOnly Date(int month, int day)
    {
        return new DateOnly(Year, month, day);
    }

    private static Task<IReadOnlyList<PeriodResponse>> Periods(Data data)
    {
        return Get<IReadOnlyList<PeriodResponse>>(data.Accountant, $"books/{data.BookId}/periods");
    }

    private static async Task<Guid> Period(Data data, int year, int number)
    {
        return (await Periods(data)).Single(period => period.Year == year && period.Number == number).Id;
    }

    private static Task<CloseChecklistResponse> Checklist(Data data, Guid period)
    {
        return Get<CloseChecklistResponse>(data.Accountant, $"periods/{period}/close-checklist");
    }

    private static Task<ProfitAndLossResponse> Profit(Data data, int period, Guid? branch = null, int? year = null)
    {
        var filter = branch is { } id ? $"&branchId={id}" : "";
        return Get<ProfitAndLossResponse>(data.Accountant, $"books/{data.BookId}/profit-and-loss?year={year ?? Year}&period={period}{filter}");
    }

    private static Task<BalanceSheetResponse> Balance(Data data, DateOnly asAt)
    {
        return Get<BalanceSheetResponse>(data.Accountant, $"books/{data.BookId}/balance-sheet?asAt={asAt:yyyy-MM-dd}");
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

    private sealed record Data(Guid Tenant, HttpClient Preparer, HttpClient Accountant, HttpClient Controller, Guid OwnerId, Guid BranchA, Guid BranchB,
        Guid BookId, Dictionary<string, Guid> Accounts) : IDisposable
    {
        public void Dispose()
        {
            Preparer.Dispose();
            Accountant.Dispose();
            Controller.Dispose();
        }
    }
}
