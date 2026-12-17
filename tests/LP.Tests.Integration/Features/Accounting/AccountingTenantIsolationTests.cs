using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using LP.Application.Features.Accounting.Posting;
using LP.Domain.Shared.Contracts.Common;
using LP.Persistence.Features.Accounting.DataContext;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.Tests.Integration.TestFixtures;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LP.Tests.Integration.Features.Accounting;

[Collection("Starter API")]
public sealed class AccountingTenantIsolationTests(LlanPharmWebApplicationFactory factory)
{
    private const string Root = "/api/v1/accounting/";
    private const string Operations = "branches.view,branches.manage,stock.view,stock.manage";
    private const string Accountant = "accounting.view,accounting.configure,accounting.prepare_journals,accounting.post_journals,accounting.manage_periods";
    // The year of last month, because only a period that has ended can close: in January these tests use the year before.
    private static readonly int Year = TimeProvider.System.GetUtcNow().AddMonths(-1).Year;

    [Fact]
    public async Task TenantModulePermissionsAndMfaProtectTheLedger()
    {
        using var data = await Prepare();
        var foreignTenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(foreignTenant, "Accounting");
        using var foreign = Client(foreignTenant, "foreign", Accountant);
        using var anonymous = factory.CreateClient();
        using var viewer = Client(data.Tenant, "viewer", "accounting.view");
        using var noMfa = Client(data.Tenant, "no-mfa", Accountant, false);

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Root + "books")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await noMfa.GetAsync(Root + "books")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsJsonAsync(Root + "journals", Journal(data, "Manual", Date(3, 1), 100m))).StatusCode);
        Assert.Single(await Get<IReadOnlyList<BookResponse>>(viewer, "books"));

        Assert.Empty(await Get<IReadOnlyList<BookResponse>>(foreign, "books"));
        Assert.Empty(await Get<IReadOnlyList<LegalOwnerOptionResponse>>(foreign, "legal-owners"));
        Assert.Empty(await Get<IReadOnlyList<AccountResponse>>(foreign, $"books/{data.BookId}/accounts"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.PostAsJsonAsync(Root + "journals", Journal(data, "Manual", Date(3, 1), 100m))).StatusCode);
        var draft = await Post(data.Preparer, "journals", Journal(data, "Manual", Date(3, 1), 100m));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.PostAsync(Root + $"journals/{draft}/post", null)).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.GetAsync(Root + $"journals/{draft}")).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.PostAsJsonAsync(Root + "books", new CreateBookRequest(data.OwnerId, "STEAL", Year))).StatusCode);

        // A workspace without the Accounting module cannot reach the ledger even with every permission.
        var plainTenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(plainTenant);
        using var plain = Client(plainTenant, "plain", Accountant);
        Assert.Equal(HttpStatusCode.Forbidden, (await plain.GetAsync(Root + "books")).StatusCode);
    }

    [Fact]
    public async Task ManualJournalsNeedASecondPersonBalancedLinesBranchesAndNoControlAccounts()
    {
        using var data = await Prepare();
        var accounts = await Accounts(data);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsJsonAsync(Root + "journals", new CreateJournalRequest(data.BookId, "Manual",
            Date(3, 1), false, "Unbalanced", [Line(accounts["6100"], data.BranchA, 10m, 0m), Line(accounts["1130"], null, 0m, 9m)]))).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsJsonAsync(Root + "journals", new CreateJournalRequest(data.BookId, "Manual",
            Date(3, 1), false, "Missing branch", [Line(accounts["6100"], null, 10m, 0m), Line(accounts["1130"], null, 0m, 10m)]))).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsJsonAsync(Root + "journals", new CreateJournalRequest(data.BookId, "Manual",
            Date(3, 1), false, "Control account", [Line(accounts["2100"], null, 10m, 0m), Line(accounts["1130"], null, 0m, 10m)]))).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsJsonAsync(Root + "journals", new CreateJournalRequest(data.BookId, "Manual",
            Date(3, 1), false, "Header account", [Line(accounts["6000"], data.BranchA, 10m, 0m), Line(accounts["1130"], null, 0m, 10m)]))).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsJsonAsync(Root + "journals", new CreateJournalRequest(data.BookId, "Manual",
            Date(3, 1), false, "Foreign branch", [Line(accounts["6100"], Guid.CreateVersion7(), 10m, 0m), Line(accounts["1130"], null, 0m, 10m)]))).StatusCode);

        var draft = await Post(data.Preparer, "journals", Journal(data, "Manual", Date(3, 1), 250m));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsync(Root + $"journals/{draft}/post", null)).StatusCode);
        await Post(data.Approver, $"journals/{draft}/post", null);
        var posted = await Get<JournalResponse>(data.Approver, $"journals/{draft}");
        Assert.Equal("Posted", posted.Summary.Status);
        Assert.Equal(1, posted.Summary.Number);
        Assert.Equal("approver", posted.Summary.PostedBy);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Approver.PostAsync(Root + $"journals/{draft}/post", null)).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsync(Root + $"journals/{draft}/discard", null)).StatusCode);

        var reversal = await Post(data.Approver, $"journals/{draft}/reverse", new ReverseJournalRequest(Date(3, 2), "Posted to the wrong branch"));
        var reversed = await Get<JournalResponse>(data.Approver, $"journals/{reversal}");
        Assert.Equal(draft, reversed.Summary.ReversalOfId);
        Assert.Equal(250m, reversed.Lines.Single(line => line.AccountCode == "1130").Debit);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Approver.PostAsJsonAsync(Root + $"journals/{draft}/reverse", new ReverseJournalRequest(Date(3, 2), "Again"))).StatusCode);

        var discarded = await Post(data.Preparer, "journals", Journal(data, "Manual", Date(3, 1), 5m));
        await Post(data.Preparer, $"journals/{discarded}/discard", null);
        Assert.Equal("Discarded", (await Get<JournalResponse>(data.Approver, $"journals/{discarded}")).Summary.Status);
    }

    [Fact]
    public async Task ClosedPeriodsRefuseManualWorkAndPushLateSubledgerPostingsForward()
    {
        using var data = await Prepare();
        var periods = await Get<IReadOnlyList<PeriodResponse>>(data.Approver, $"books/{data.BookId}/periods");
        Assert.Equal(13, periods.Count(period => period.Year == Year));
        var january = periods.Single(period => period.Year == Year && period.Number == 1);
        await Post(data.Approver, $"periods/{january.Id}/close", null);

        var manual = await Post(data.Preparer, "journals", Journal(data, "Manual", Date(1, 20), 40m));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Approver.PostAsync(Root + $"journals/{manual}/post", null)).StatusCode);

        var request = new PostingRequest(data.OwnerId, "TestSale", "SALE-1", Date(1, 15), "Late branch sale",
            // No VAT line: since M13.3 a VAT line must carry the tax of a taxed line (AccountingVatTests covers taxed sales).
            [new PostingLine("cash-on-hand", data.BranchA, 100m, 0m, null),
             new PostingLine("cost-of-sales", data.BranchA, 60m, 0m, null), new PostingLine("inventory", data.BranchA, 0m, 60m, null),
             new PostingLine("retained-earnings", null, 0m, 100m, "Fixture balancing line")]);
        var first = await Submit(data.Tenant, request);
        Assert.True(first.IsSuccess, first.Message);
        var replay = await Submit(data.Tenant, request);
        Assert.True(replay.IsSuccess, replay.Message);
        Assert.Equal(first.Data, replay.Data);
        var changed = await Submit(data.Tenant, request with { Narration = "Different content" });
        Assert.False(changed.IsSuccess);

        var late = await Get<JournalResponse>(data.Approver, $"journals/{first.Data}");
        Assert.True(late.Summary.IsLate);
        Assert.Equal(Date(1, 15), late.Summary.TransactionDate);
        Assert.Equal(Date(2, 1), late.Summary.PostingDate);

        Assert.Equal(HttpStatusCode.BadRequest, (await data.Approver.PostAsJsonAsync(Root + $"periods/{january.Id}/reopen", new ReopenPeriodRequest(""))).StatusCode);
        await Post(data.Approver, $"periods/{january.Id}/reopen", new ReopenPeriodRequest("Supplier credit note found after close"));
        await Post(data.Approver, $"journals/{manual}/post", null);
        Assert.Equal(Date(1, 20), (await Get<JournalResponse>(data.Approver, $"journals/{manual}")).Summary.PostingDate);
    }

    [Fact]
    public async Task TrialBalanceBalancesAndFiltersByBranch()
    {
        using var data = await Prepare();
        var accounts = await Accounts(data);
        var opening = await Post(data.Preparer, "journals", new CreateJournalRequest(data.BookId, "Opening", Date(1, 1), false, "Opening balances",
            [Line(accounts["1130"], null, 500_000m, 0m), Line(accounts["1510"], data.BranchA, 200_000m, 0m), Line(accounts["3900"], null, 0m, 700_000m)]));
        await Post(data.Approver, $"journals/{opening}/post", null);
        var rent = await Post(data.Preparer, "journals", Journal(data, "Manual", Date(2, 5), 45_000m));
        await Post(data.Approver, $"journals/{rent}/post", null);
        var rentB = await Post(data.Preparer, "journals", new CreateJournalRequest(data.BookId, "Manual", Date(2, 5), false, "Branch B rent",
            [Line(accounts["6100"], data.BranchB, 30_000m, 0m), Line(accounts["1130"], null, 0m, 30_000m)]));
        await Post(data.Approver, $"journals/{rentB}/post", null);

        var whole = await Get<TrialBalanceResponse>(data.Approver, $"books/{data.BookId}/trial-balance?from={Date(2, 1):yyyy-MM-dd}&to={Date(2, 28):yyyy-MM-dd}");
        Assert.Equal(whole.TotalClosingDebit, whole.TotalClosingCredit);
        Assert.Equal(700_000m, whole.TotalClosingDebit);
        var rentRow = whole.Rows.Single(row => row.Code == "6100");
        Assert.Equal(75_000m, rentRow.MovementDebit);
        Assert.Equal(500_000m, whole.Rows.Single(row => row.Code == "1130").OpeningDebit);

        var branchB = await Get<TrialBalanceResponse>(data.Approver, $"books/{data.BookId}/trial-balance?from={Date(2, 1):yyyy-MM-dd}&to={Date(2, 28):yyyy-MM-dd}&branchId={data.BranchB}");
        Assert.Equal(30_000m, branchB.Rows.Single(row => row.Code == "6100").MovementDebit);
        Assert.DoesNotContain(branchB.Rows, row => row.Code == "1510");

        var ledger = await Get<AccountLedgerResponse>(data.Approver, $"accounts/{accounts["1130"]}/ledger?from={Date(2, 1):yyyy-MM-dd}&to={Date(2, 28):yyyy-MM-dd}");
        Assert.Equal(500_000m, ledger.OpeningBalance);
        Assert.Equal(425_000m, ledger.ClosingBalance);
        Assert.Equal(425_000m, ledger.Rows[^1].Balance);

        // The database itself refuses to change posted lines.
        await using var scope = factory.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IWorkspaceTenantOverride>().TenantId = data.Tenant;
        var db = scope.ServiceProvider.GetRequiredService<AccountingDBContext>();
        await Assert.ThrowsAnyAsync<Exception>(() => db.Database.ExecuteSqlRawAsync(
            "UPDATE accounting.\"JournalLine\" SET \"Debit\" = \"Debit\" + 1 WHERE \"JournalId\" = {0}", rent));
    }

    private async Task<Data> Prepare()
    {
        var tenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant, "Accounting");
        var setup = Client(tenant, "setup", Operations);
        var owner = await OperationsPost(setup, "stock/owners", new CreateLegalOwnerRequest("OWNER", "Synthetic pharmacy owner", "TEST-REG"));
        var branchA = await Branch(setup, "BRA");
        var branchB = await Branch(setup, "BRB");
        await OperationsPost(setup, $"stock/branches/{branchA}/owner", new BindBranchOwnerRequest(owner, "Africa/Nairobi"));
        await OperationsPost(setup, $"stock/branches/{branchB}/owner", new BindBranchOwnerRequest(owner, "Africa/Nairobi"));
        setup.Dispose();
        var preparer = Client(tenant, "preparer", Accountant);
        var approver = Client(tenant, "approver", Accountant);
        var book = await Post(approver, "books", new CreateBookRequest(owner, "MAIN", Year));
        return new Data(tenant, preparer, approver, owner, branchA, branchB, book);
    }

    private static async Task<Dictionary<string, Guid>> Accounts(Data data)
    {
        return (await Get<IReadOnlyList<AccountResponse>>(data.Approver, $"books/{data.BookId}/accounts")).ToDictionary(account => account.Code, account => account.Id);
    }

    private static CreateJournalRequest Journal(Data data, string kind, DateOnly date, decimal amount)
    {
        var accounts = Accounts(data).GetAwaiter().GetResult();
        return new CreateJournalRequest(data.BookId, kind, date, false, "Branch rent",
            [Line(accounts["6100"], data.BranchA, amount, 0m), Line(accounts["1130"], null, 0m, amount)]);
    }

    private static JournalLineRequest Line(Guid account, Guid? branch, decimal debit, decimal credit)
    {
        return new JournalLineRequest(account, branch, debit, credit, null);
    }

    private static DateOnly Date(int month, int day)
    {
        return new DateOnly(Year, month, day);
    }

    private async Task<AppResponse<Guid>> Submit(Guid tenant, PostingRequest request)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IWorkspaceTenantOverride>().TenantId = tenant;
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(new SubmitPostingCommand(request));
    }

    private HttpClient Client(Guid tenant, string actor, string permissions, bool mfa = true)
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

    private static async Task<Guid> OperationsPost(HttpClient client, string route, object body)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/operations/" + route, body);
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<AppResponse<Guid>>())!.Data;
    }

    private static async Task<Guid> Post(HttpClient client, string route, object? body)
    {
        using var response = body is null ? await client.PostAsync(Root + route, null) : await client.PostAsJsonAsync(Root + route, body);
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<AppResponse<Guid>>())!.Data;
    }

    private static async Task<T> Get<T>(HttpClient client, string route)
    {
        using var response = await client.GetAsync(Root + route);
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<AppResponse<T>>())!.Data!;
    }

    private sealed record Data(Guid Tenant, HttpClient Preparer, HttpClient Approver, Guid OwnerId, Guid BranchA, Guid BranchB, Guid BookId) : IDisposable
    {
        public void Dispose()
        {
            Preparer.Dispose();
            Approver.Dispose();
        }
    }
}
