using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Cash.Dtos;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using LP.SharedKernel.Features.Accounting.Payables.Dtos;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.Tests.Integration.TestFixtures;

namespace LP.Tests.Integration.Features.Accounting;

/// <summary>Registered cash accounts, transfers, statement import, matching and the bank reconciliation.</summary>
[Collection("Starter API")]
public sealed class AccountingCashTests(LlanPharmWebApplicationFactory factory)
{
    private const string Root = "/api/v1/accounting/";
    private const string Stock = "/api/v1/operations/stock/";
    private const string StockPermissions = "catalog.view,catalog.manage,catalog.approve,stock.view,stock.manage,branches.view,branches.manage";
    private const string View = "accounting.view";
    private const string Cash = "accounting.view,accounting.configure,accounting.prepare_journals,accounting.post_journals,accounting.manage_periods,"
        + "accounting.prepare_payables,accounting.post_payables,accounting.prepare_cash,accounting.post_cash";

    private static readonly int Year = TimeProvider.System.GetUtcNow().Year;
    private static readonly StatementLayoutDto Layout = new(",", "Date", "dd/MM/yyyy", "Details", "Ref", null, "In", "Out", null, null);

    [Fact]
    public async Task RegisteredAccountsTakeOnlyDocumentsAndTransfersNeedASecondPerson()
    {
        using var data = await Prepare();
        using var viewer = Client(data.Tenant, "viewer", View);

        // Registration follows the ledger account's own rules, once per account and branch.
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsJsonAsync(Root + "cash-accounts", Account(data, "1130", null, "Bank"))).StatusCode);
        await Refused(data.Preparer, "cash-accounts", Account(data, "2100", null, "Bank"));
        await Refused(data.Preparer, "cash-accounts", Account(data, "1110", null, "Cash"));
        await Refused(data.Preparer, "cash-accounts", Account(data, "1130", data.BranchA, "Bank"));
        Assert.Equal(HttpStatusCode.BadRequest, (await data.Preparer.PostAsJsonAsync(Root + "cash-accounts",
            Account(data, "1130", null, "Bank") with
            {
                Layout = Layout with
                {
                    AmountColumn = "Amount"
                }
            })).StatusCode);

        // A manual journal may use the account until it is registered, and an opening journal always may.
        var opening = await Journal(data, "Opening", "1130", 50_000m);
        var manual = await Post(data.Preparer, "journals", JournalRequest(data, "Manual", "1130", 10m));
        var bank = await Post(data.Preparer, "cash-accounts", Account(data, "1130", null, "Bank") with
        {
            Layout = Layout
        });

        await Refused(data.Preparer, "cash-accounts", Account(data, "1130", null, "Bank"));
        var till = await Post(data.Preparer, "cash-accounts", Account(data, "1110", data.BranchA, "Cash"));
        await Refused(data.Approver, $"journals/{manual}/post", null);
        await Refused(data.Preparer, "journals", JournalRequest(data, "Manual", "1130", 10m));
        Assert.NotEqual(Guid.Empty, opening);
        await Refused(data.Preparer, "cash-transactions", Transaction(data, "Payment", bank, "1110", 10m) with
        {
            CounterBranchId = data.BranchA
        });

        // The ledger account keeps the rule its registration relies on.
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PutAsJsonAsync(Root + $"accounts/{data.Accounts["1130"]}",
            new UpdateAccountRequest("Bank", false, false))).StatusCode);

        // Drawing float from the bank: prepared by one person, posted by another, once.
        var transfer = new CreateCashTransactionRequest(data.BookId, "Transfer", bank, till, null, null, Date(3, 5), "CHQ-000777", "Till float", 8_000m, null);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsJsonAsync(Root + "cash-transactions", transfer)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await data.Preparer.PostAsJsonAsync(Root + "cash-transactions",
            transfer with
            {
                ToCashAccountId = bank
            })).StatusCode);

        var transferId = await Post(data.Preparer, "cash-transactions", transfer);
        await Refused(data.Preparer, $"cash-transactions/{transferId}/post", null);
        await Post(data.Approver, $"cash-transactions/{transferId}/post", null);
        await Refused(data.Approver, $"cash-transactions/{transferId}/post", null);
        await Refused(data.Preparer, $"cash-transactions/{transferId}/discard", null);
        var posted = Assert.Single(await Get<IReadOnlyList<CashTransactionResponse>>(viewer, $"books/{data.BookId}/cash-transactions?status=Posted"));
        var journal = await Get<JournalResponse>(viewer, $"journals/{posted.JournalId}");
        Assert.Equal("CashTransfer", journal.Summary.SourceKind);
        Assert.Equal([("1110", (Guid?)data.BranchA, 8_000m, 0m), ("1130", null, 0m, 8_000m)],
            journal.Lines.Select(line => (line.AccountCode, line.BranchId, line.Debit, line.Credit)));

        var balances = (await Get<IReadOnlyList<CashAccountResponse>>(viewer, $"books/{data.BookId}/cash-accounts")).ToDictionary(item => item.Id);
        Assert.Equal((42_000m, 8_000m), (balances[bank].LedgerBalance, balances[till].LedgerBalance));
        Assert.Null(balances[bank].StatementBalance);

        // An account with money in it stays active, and a supplier can now be paid only from a registered account.
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PutAsJsonAsync(Root + $"cash-accounts/{till}",
            new UpdateCashAccountRequest("Cash on hand", null, null, false))).StatusCode);

        var supplier = await Post(data.Preparer, "suppliers", new CreateSupplierRequest(data.BookId, "SUP-C", "Synthetic supplier", null, 30, null, null));
        var payment = new CreateSupplierPaymentRequest(data.BookId, supplier, data.Accounts["1140"], null, Date(3, 6), "PB-1", 100m, []);
        await Refused(data.Preparer, "supplier-payments", payment);
        await Post(data.Preparer, "supplier-payments", payment with
        {
            PaymentAccountId = data.Accounts["1130"]
        });

        // Another workspace sees none of it.
        var otherTenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(otherTenant, "Accounting");
        using var outsider = Client(otherTenant, "outsider", Cash);
        Assert.False((await outsider.GetAsync(Root + $"cash-accounts/{bank}/matching")).IsSuccessStatusCode);
        Assert.False((await outsider.GetAsync(Root + $"books/{data.BookId}/cash-accounts")).IsSuccessStatusCode);
        Assert.False((await Upload(outsider, bank, Date(3, 1), Date(3, 31), 0m, 0m, "")).IsSuccessStatusCode);
    }

    [Fact]
    public async Task StatementsImportOnceMatchTheLedgerAndReconcile()
    {
        using var data = await Prepare();
        await Journal(data, "Opening", "1130", 50_000m);
        var bank = await Post(data.Preparer, "cash-accounts", Account(data, "1130", null, "Bank"));
        var till = await Post(data.Preparer, "cash-accounts", Account(data, "1110", data.BranchA, "Cash"));
        string[] march =
        [
            $"05/03/{Year},CHQ000777,Cheque withdrawal,8000.00,",
            $"09/03/{Year},,Ledger fee,150.00,",
            $"10/03/{Year},FT900,Counter deposit,,\"3,000.00\""
        ];

        // A layout comes first, and the file must add up to the balances printed on the statement.
        await UploadRefused(data, bank, Date(3, 1), Date(3, 10), 50_000m, 44_850m, march);
        Assert.True((await data.Preparer.PutAsJsonAsync(Root + $"cash-accounts/{bank}", new UpdateCashAccountRequest("Main bank", "000-TEST", Layout, true)))
            .IsSuccessStatusCode);

        await UploadRefused(data, till, Date(3, 1), Date(3, 10), 50_000m, 44_850m, march);
        await UploadRefused(data, bank, Date(3, 1), Date(3, 10), 50_000m, 44_851m, march);
        await UploadRefused(data, bank, Date(3, 6), Date(3, 10), 50_000m, 44_850m, march);
        var first = await Import(data, bank, Date(3, 1), Date(3, 10), 50_000m, 44_850m, march);

        // The same file adds nothing; a longer export adds only its new rows; a gap or another opening balance is refused.
        await UploadRefused(data, bank, Date(3, 1), Date(3, 10), 50_000m, 44_850m, march);
        string[] longer = [.. march, $"12/03/{Year},FT901,Counter deposit,,3000.00"];
        await UploadRefused(data, bank, Date(3, 12), Date(3, 15), 44_850m, 47_850m, longer[3..]);
        await UploadRefused(data, bank, Date(3, 11), Date(3, 15), 44_000m, 47_000m, longer[3..]);
        await UploadRefused(data, bank, Date(3, 1), Date(3, 15), 50_000m, 47_850m, [march[0], $"09/03/{Year},,Other fee,150.00,", march[2], longer[3]]);
        var second = await Import(data, bank, Date(3, 1), Date(3, 15), 50_000m, 47_850m, longer);
        var statements = await Get<IReadOnlyList<BankStatementResponse>>(data.Approver, $"cash-accounts/{bank}/statements");
        Assert.Equal([(second, 1, 3), (first, 3, 0)], statements.Select(item => (item.Id, item.LineCount, item.DuplicateCount)));

        // Only the latest import can be voided; voiding it lets the file be imported again.
        await Refused(data.Preparer, $"bank-statements/{first}/void", null);
        await Post(data.Preparer, $"bank-statements/{second}/void", null);
        second = await Import(data, bank, Date(3, 1), Date(3, 15), 50_000m, 47_850m, longer);

        // The drawn cheque is suggested by its number and the opening balance because nothing else fits it.
        await PostedTransaction(data, new CreateCashTransactionRequest(data.BookId, "Transfer", bank, till, null, null, Date(3, 2), "CHQ000777", "Till float", 8_000m, null));
        var view = await Matching(data, bank);
        Assert.Equal([(50_000m, true), (-8_000m, false), (-150m, false), (3_000m, false), (3_000m, false)],
            view.StatementLines.Select(line => (line.Amount, line.IsBroughtForward)));

        Assert.Equal(2, view.Suggestions.Count);
        var cheque = Assert.Single(view.Suggestions, item => item.ByReference);
        Assert.Equal(-8_000m, view.LedgerLines.Single(line => line.Id == cheque.LedgerLineId).Amount);
        var unequal = new BankMatchGroup([view.StatementLines[0].Id], [cheque.LedgerLineId]);
        await Refused(data.Preparer, $"cash-accounts/{bank}/matches", new CreateBankMatchesRequest([unequal]));
        var accepted = new CreateBankMatchesRequest(view.Suggestions.Select(item => new BankMatchGroup([item.StatementLineId], [item.LedgerLineId])).ToArray());
        await Post(data.Preparer, $"cash-accounts/{bank}/matches", accepted);
        await Refused(data.Preparer, $"cash-accounts/{bank}/matches", accepted);

        // The fee is explained from its statement line: same amount, same direction, one draft at a time, matched when posted.
        var fee = (await Matching(data, bank)).StatementLines.Single(line => line.Amount == -150m);
        var charge = Transaction(data, "Payment", bank, "6130", 150m) with
        {
            CounterBranchId = data.BranchA,
            StatementLineId = fee.Id
        };

        await Refused(data.Preparer, "cash-transactions", charge with
        {
            Amount = 151m
        });

        await Refused(data.Preparer, "cash-transactions", charge with
        {
            Kind = "Receipt"
        });

        await Refused(data.Preparer, "cash-transactions", charge with
        {
            CounterBranchId = null
        });

        var chargeId = await Post(data.Preparer, "cash-transactions", charge);
        await Refused(data.Preparer, "cash-transactions", charge);
        Assert.Equal(chargeId, (await Matching(data, bank)).StatementLines.Single(line => line.Id == fee.Id).DraftTransactionId);
        await Post(data.Approver, $"cash-transactions/{chargeId}/post", null);
        Assert.DoesNotContain((await Matching(data, bank)).StatementLines, line => line.Id == fee.Id);

        // Two deposits on the statement were banked as one amount, and a later cheque has not cleared.
        await PostedTransaction(data, new CreateCashTransactionRequest(data.BookId, "Transfer", till, bank, null, null, Date(3, 10), "DEP-1", "Takings", 6_000m, null));
        await PostedTransaction(data, Transaction(data, "Payment", bank, "6900", 700m) with
        {
            CounterBranchId = data.BranchA,
            TransactionDate = Date(3, 14),
            Reference = "CHQ000778"
        });

        view = await Matching(data, bank);
        Assert.Empty(view.Suggestions);
        await Post(data.Preparer, $"cash-accounts/{bank}/matches", new CreateBankMatchesRequest([new BankMatchGroup(
            view.StatementLines.Select(line => line.Id).ToArray(), [view.LedgerLines.Single(line => line.Amount == 6_000m).Id])]));

        // An import whose lines are matched stays.
        await Refused(data.Preparer, $"bank-statements/{second}/void", null);

        var report = await Reconciliation(data, bank, Date(3, 15));
        Assert.Equal((47_850m, -700m, 0m, 47_150m, 47_150m, 0m), (report.StatementBalance, report.LedgerOnlyTotal, report.StatementOnlyTotal,
            report.ExpectedLedgerBalance, report.LedgerBalance, report.Difference));

        Assert.Equal(Date(3, 15), report.StatementDate);

        // On 10 March the second deposit had not reached the bank, so that whole match is still open on both sides.
        var earlier = await Reconciliation(data, bank, Date(3, 10));
        Assert.Equal((44_850m, 6_000m, 3_000m, 0m), (earlier.StatementBalance, earlier.LedgerOnlyTotal, earlier.StatementOnlyTotal, earlier.Difference));
        Assert.False((await data.Approver.GetAsync(Root + $"cash-accounts/{till}/reconciliation?asAt={Date(3, 15):yyyy-MM-dd}")).IsSuccessStatusCode);

        // Undoing a match frees its lines and leaves the ledger and the report's difference alone.
        var match = (await Matching(data, bank)).RecentMatches.Single(item => item.StatementLines.Count == 2);
        await Post(data.Preparer, $"bank-matches/{match.Id}/undo", null);
        await Refused(data.Preparer, $"bank-matches/{match.Id}/undo", null);
        var undone = await Reconciliation(data, bank, Date(3, 15));
        Assert.Equal((6_000m, 5_300m, 47_150m, 0m), (undone.StatementOnlyTotal, undone.LedgerOnlyTotal, undone.LedgerBalance, undone.Difference));
        var account = (await Get<IReadOnlyList<CashAccountResponse>>(data.Approver, $"books/{data.BookId}/cash-accounts")).Single(item => item.Id == bank);
        Assert.Equal((47_150m, (decimal?)47_850m, (DateOnly?)Date(3, 15), 2), (account.LedgerBalance, account.StatementBalance, account.StatementDate,
            account.UnmatchedStatementLines));
    }

    private static CreateCashAccountRequest Account(Data data, string code, Guid? branch, string kind)
    {
        return new CreateCashAccountRequest(data.BookId, data.Accounts[code], branch, kind, "Synthetic " + code, null, null);
    }

    private static CreateCashTransactionRequest Transaction(Data data, string kind, Guid cash, string counter, decimal amount)
    {
        return new CreateCashTransactionRequest(data.BookId, kind, cash, null, data.Accounts[counter], null, Date(3, 9), "REF-1", "Synthetic", amount, null);
    }

    private static CreateJournalRequest JournalRequest(Data data, string kind, string code, decimal amount)
    {
        return new CreateJournalRequest(data.BookId, kind, Date(1, 1), false, "Synthetic journal",
            [new JournalLineRequest(data.Accounts[code], null, amount, 0m, null), new JournalLineRequest(data.Accounts["3100"], null, 0m, amount, null)]);
    }

    private static async Task<Guid> Journal(Data data, string kind, string code, decimal amount)
    {
        var id = await Post(data.Preparer, "journals", JournalRequest(data, kind, code, amount));
        return await Post(data.Approver, $"journals/{id}/post", null);
    }

    private static async Task PostedTransaction(Data data, CreateCashTransactionRequest request)
    {
        var id = await Post(data.Preparer, "cash-transactions", request);
        await Post(data.Approver, $"cash-transactions/{id}/post", null);
    }

    private static Task<CashMatchingResponse> Matching(Data data, Guid account)
    {
        return Get<CashMatchingResponse>(data.Approver, $"cash-accounts/{account}/matching");
    }

    private static Task<CashReconciliationResponse> Reconciliation(Data data, Guid account, DateOnly asAt)
    {
        return Get<CashReconciliationResponse>(data.Approver, $"cash-accounts/{account}/reconciliation?asAt={asAt:yyyy-MM-dd}");
    }

    private static async Task<Guid> Import(Data data, Guid account, DateOnly from, DateOnly to, decimal opening, decimal closing, params string[] rows)
    {
        using var response = await Upload(data.Preparer, account, from, to, opening, closing, rows);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<AppResponse<Guid>>())!.Data;
    }

    private static async Task UploadRefused(Data data, Guid account, DateOnly from, DateOnly to, decimal opening, decimal closing, params string[] rows)
    {
        using var response = await Upload(data.Preparer, account, from, to, opening, closing, rows);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    private static async Task<HttpResponseMessage> Upload(HttpClient client, Guid account, DateOnly from, DateOnly to, decimal opening, decimal closing,
        params string[] rows)
    {
        using var form = new MultipartFormDataContent();
        using var file = new ByteArrayContent(Encoding.UTF8.GetBytes("Date,Ref,Details,Out,In\n" + string.Join('\n', rows)));
        using var fromField = new StringContent(from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        using var toField = new StringContent(to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        using var openingField = new StringContent(opening.ToString(CultureInfo.InvariantCulture));
        using var closingField = new StringContent(closing.ToString(CultureInfo.InvariantCulture));
        form.Add(file, "File", "statement.csv");
        form.Add(fromField, "FromDate");
        form.Add(toField, "ToDate");
        form.Add(openingField, "OpeningBalance");
        form.Add(closingField, "ClosingBalance");
        return await client.PostAsync(Root + $"cash-accounts/{account}/statements", form);
    }

    private static async Task Refused(HttpClient client, string route, object? body)
    {
        using var response = body is null ? await client.PostAsync(Root + route, null) : await client.PostAsJsonAsync(Root + route, body);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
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
        var owner = await StockPost(stock, "owners", new CreateLegalOwnerRequest("OWNER", "Synthetic pharmacy owner", "TEST-REG"));
        var branch = await Branch(stock, "BRA");
        await StockPost(stock, $"branches/{branch}/owner", new BindBranchOwnerRequest(owner, "Africa/Nairobi"));
        var preparer = Client(tenant, "cash-clerk", Cash);
        var approver = Client(tenant, "cash-approver", Cash);
        var book = await Post(approver, "books", new CreateBookRequest(owner, "MAIN", Year));
        var accounts = (await Get<IReadOnlyList<AccountResponse>>(approver, $"books/{book}/accounts")).ToDictionary(item => item.Code, item => item.Id);
        return new Data(tenant, preparer, approver, branch, book, accounts);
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

    private static async Task<Guid> StockPost(HttpClient client, string route, object body)
    {
        using var response = await client.PostAsJsonAsync(Stock + route, body);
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

    private sealed record Data(Guid Tenant, HttpClient Preparer, HttpClient Approver, Guid BranchA, Guid BookId, Dictionary<string, Guid> Accounts) : IDisposable
    {
        public void Dispose()
        {
            Preparer.Dispose();
            Approver.Dispose();
        }
    }
}
