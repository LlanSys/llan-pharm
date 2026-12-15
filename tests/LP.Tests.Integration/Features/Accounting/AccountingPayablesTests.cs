using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using LP.Application.Features.Accounting.Posting;
using LP.Domain.Shared.Contracts.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using LP.SharedKernel.Features.Accounting.Payables.Dtos;
using LP.SharedKernel.Features.Accounting.Tax.Dtos;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.Tests.Integration.TestFixtures;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace LP.Tests.Integration.Features.Accounting;

/// <summary>Supplier accounts, expense invoices and credit notes, supplier payments and allocations, and the payables reports.</summary>
[Collection("Starter API")]
public sealed class AccountingPayablesTests(LlanPharmWebApplicationFactory factory)
{
    private const string Root = "/api/v1/accounting/";
    private const string Stock = "/api/v1/operations/stock/";
    private const string StockPermissions = "branches.view,branches.manage,catalog.view,catalog.manage,catalog.approve";
    private const string Payables = "accounting.view,accounting.configure,accounting.prepare_payables,accounting.post_payables";
    private static readonly int Year = TimeProvider.System.GetUtcNow().Year;

    [Fact]
    public async Task InvoicesAndCreditNotesNeedASecondPersonAndPostExpensesVatAndPayables()
    {
        using var data = await Prepare();
        using var viewer = Client(data.Tenant, "viewer", "accounting.view");
        using var journalsOnly = Client(data.Tenant, "journals-only", "accounting.view,accounting.prepare_journals,accounting.post_journals");

        // Supplier accounts: a KRA PIN in its format, unique codes and a payables control account.
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsJsonAsync(Root + "suppliers", Supplier(data, "SUP-1"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await journalsOnly.PostAsJsonAsync(Root + "suppliers", Supplier(data, "SUP-1"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await data.Preparer.PostAsJsonAsync(Root + "suppliers",
            Supplier(data, "SUP-1") with { KraPin = "12345" })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsJsonAsync(Root + "suppliers",
            Supplier(data, "SUP-1") with { PayablesAccountId = data.Accounts["6900"] })).StatusCode);
        var supplier = await Post(data.Preparer, "suppliers", Supplier(data, "sup-1"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsJsonAsync(Root + "suppliers", Supplier(data, "SUP-1"))).StatusCode);
        var listed = Assert.Single(await Get<IReadOnlyList<SupplierResponse>>(data.Approver, $"books/{data.BookId}/suppliers"));
        Assert.Equal(("SUP-1", "P051234567X", "2100 Trade payables", 0m), (listed.Code, listed.KraPin, listed.PayablesAccount, listed.Balance));

        // Lines are priced from the rate in force; a control account, a missing branch or a missing eTIMS number is refused.
        SupplierDocumentLineRequest[] lines =
        [
            new(data.Accounts["6110"], data.BranchA, "Electricity, March", 10_000m, data.Vat16),
            new(data.Accounts["6900"], data.BranchA, "Water delivery", 500m, data.Exempt)
        ];
        var invoice = Invoice(data, supplier, "INV-100", Date(3, 10), lines);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsJsonAsync(Root + "supplier-invoices",
            invoice with { EtimsInvoiceNumber = null })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsJsonAsync(Root + "supplier-invoices",
            invoice with { Lines = [lines[0] with { AccountId = data.Accounts["1310"] }] })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsJsonAsync(Root + "supplier-invoices",
            invoice with { Lines = [lines[0] with { BranchId = null }] })).StatusCode);
        var invoiceId = await Post(data.Preparer, "supplier-invoices", invoice);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsJsonAsync(Root + "supplier-invoices", invoice)).StatusCode);

        var draft = await Document(data, invoiceId);
        Assert.Equal(("Draft", 10_500m, 1_600m, 1_600m, 12_100m, Date(4, 9)),
            (draft.Status, draft.NetAmount, draft.TaxAmount, draft.RecoverableTax, draft.Total, draft.DueDate));

        // The preparer cannot post their own invoice, and journal rights alone do not post payables.
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsync(Root + $"supplier-documents/{invoiceId}/post", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await journalsOnly.PostAsync(Root + $"supplier-documents/{invoiceId}/post", null)).StatusCode);
        await Post(data.Approver, $"supplier-documents/{invoiceId}/post", null);
        var posted = await Document(data, invoiceId);
        Assert.Equal(("Posted", 12_100m, 0m), (posted.Status, posted.Open, posted.Allocated));
        var journal = await Get<JournalResponse>(data.Approver, $"journals/{posted.JournalId}");
        Assert.Equal("SupplierInvoice", journal.Summary.SourceKind);
        Assert.Equal([("6110", 10_000m, 0m), ("6900", 500m, 0m), ("1410", 1_600m, 0m), ("2100", 0m, 12_100m)],
            journal.Lines.Select(line => (line.AccountCode, line.Debit, line.Credit)));
        Assert.Equal(("VAT16", "Input", 1_600m), (journal.Lines[0].TaxCode, journal.Lines[0].TaxDirection, journal.Lines[0].TaxAmount));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Approver.PostAsync(Root + $"supplier-documents/{invoiceId}/discard", null)).StatusCode);

        // A credit note corrects the invoice, never more than it, and settles it when posted. The invoice is not altered.
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsJsonAsync(Root + "supplier-credit-notes",
            new CreateSupplierCreditNoteRequest(invoiceId, "CN-1", "ETIMS-CN-1", Date(3, 20), "Overcharge",
                [new SupplierDocumentLineRequest(data.Accounts["6110"], data.BranchA, "Overcharge", 20_000m, data.Vat16)]))).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsJsonAsync(Root + "supplier-credit-notes",
            new CreateSupplierCreditNoteRequest(invoiceId, "CN-1", "ETIMS-CN-1", Date(3, 1), "Dated before the invoice",
                [new SupplierDocumentLineRequest(data.Accounts["6110"], data.BranchA, "Overcharge", 1_000m, data.Vat16)]))).StatusCode);
        var creditId = await Post(data.Preparer, "supplier-credit-notes", new CreateSupplierCreditNoteRequest(invoiceId, "CN-1", "ETIMS-CN-1",
            Date(3, 20), "Overcharged units", [new SupplierDocumentLineRequest(data.Accounts["6110"], data.BranchA, "Overcharge", 1_000m, data.Vat16)]));
        await Post(data.Approver, $"supplier-documents/{creditId}/post", null);
        var credit = await Document(data, creditId);
        Assert.Equal(("CreditNote", "INV-100", 1_160m, 1_160m, 0m), (credit.Kind, credit.OriginalReference, credit.Total, credit.Allocated, credit.Open));
        var creditJournal = await Get<JournalResponse>(data.Approver, $"journals/{credit.JournalId}");
        Assert.Equal([("6110", 0m, 1_000m), ("1410", 0m, 160m), ("2100", 1_160m, 0m)],
            creditJournal.Lines.Select(line => (line.AccountCode, line.Debit, line.Credit)));
        var afterCredit = await Document(data, invoiceId);
        Assert.Equal((12_100m, 1_160m, 10_940m), (afterCredit.Total, afterCredit.Allocated, afterCredit.Open));

        // Input tax that cannot be claimed stays in the cost and needs no eTIMS number.
        var claimless = await Post(data.Approver, "tax-codes", new CreateTaxCodeRequest(data.BookId, "VAT16NR", "Standard, input not claimable",
            "Standard", false, "B", new DateOnly(2021, 1, 1), 16m, "HalfUp"));
        var unclaimed = await Post(data.Preparer, "supplier-invoices", Invoice(data, supplier, "INV-101", Date(3, 12),
            [new SupplierDocumentLineRequest(data.Accounts["6140"], data.BranchA, "Taxi to the bank", 100m, claimless)]) with { EtimsInvoiceNumber = null });
        await Post(data.Approver, $"supplier-documents/{unclaimed}/post", null);
        var unclaimedJournal = await Get<JournalResponse>(data.Approver, $"journals/{(await Document(data, unclaimed)).JournalId}");
        Assert.Equal([("6140", 116m, 0m), ("2100", 0m, 116m)], unclaimedJournal.Lines.Select(line => (line.AccountCode, line.Debit, line.Credit)));

        // Supplier journals belong to the ledger; the posting contract refuses them, and manual journals cannot touch 2100.
        Assert.False((await Submit(data.Tenant, new PostingRequest(data.OwnerId, "SupplierInvoice", "X-1", Date(3, 10), "Forged",
            [new PostingLine("bank-charges", data.BranchA, 10m, 0m, null), new PostingLine("trade-payables", null, 0m, 10m, null)]))).IsSuccess);
        Assert.Equal(11_056m, Assert.Single(await Get<IReadOnlyList<SupplierResponse>>(data.Approver, $"books/{data.BookId}/suppliers")).Balance);

        // Another workspace sees none of it.
        var otherTenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(otherTenant, "Accounting");
        using var outsider = Client(otherTenant, "outsider", Payables);
        Assert.False((await outsider.GetAsync(Root + $"supplier-documents/{invoiceId}")).IsSuccessStatusCode);
        Assert.False((await outsider.PostAsync(Root + $"supplier-documents/{unclaimed}/discard", null)).IsSuccessStatusCode);
        Assert.False((await outsider.GetAsync(Root + $"suppliers/{supplier}/statement?from={Date(1, 1):yyyy-MM-dd}&to={Date(12, 31):yyyy-MM-dd}"))
            .IsSuccessStatusCode);
    }

    [Fact]
    public async Task PaymentsSettleInvoicesAndTheReportsAgeStateAndReconcileThem()
    {
        using var data = await Prepare();
        var supplier = await Post(data.Preparer, "suppliers", Supplier(data, "SUP-2"));
        var first = await PostedInvoice(data, supplier, "A-1", Date(1, 10), 10_000m);
        var second = await PostedInvoice(data, supplier, "B-1", Date(3, 1), 5_000m);

        // Payments leave a bank, cash or M-Pesa account and allocate no more than is open.
        var payment = new CreateSupplierPaymentRequest(data.BookId, supplier, data.Accounts["1130"], null, Date(2, 15), "EFT-001", 15_000m,
            [new AllocationLineRequest(first, 11_600m), new AllocationLineRequest(second, 3_000m)]);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsJsonAsync(Root + "supplier-payments",
            payment with { PaymentAccountId = data.Accounts["2100"] })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsJsonAsync(Root + "supplier-payments",
            payment with { PaymentAccountId = data.Accounts["1110"] })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsJsonAsync(Root + "supplier-payments",
            payment with { Allocations = [new AllocationLineRequest(second, 6_000m)] })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await data.Preparer.PostAsJsonAsync(Root + "supplier-payments",
            payment with { Amount = 10_000m })).StatusCode);

        // A discarded draft's planned allocations never settle anything.
        var abandoned = await Post(data.Preparer, "supplier-payments", payment with { Reference = "EFT-000" });
        await Post(data.Preparer, $"supplier-payments/{abandoned}/discard", null);
        Assert.Equal(0m, (await Document(data, first)).Allocated);

        var paymentId = await Post(data.Preparer, "supplier-payments", payment);
        Assert.Equal(0m, (await Document(data, first)).Allocated);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsync(Root + $"supplier-payments/{paymentId}/post", null)).StatusCode);
        await Post(data.Approver, $"supplier-payments/{paymentId}/post", null);
        var payments = await Get<IReadOnlyList<SupplierPaymentResponse>>(data.Approver, $"books/{data.BookId}/supplier-payments?supplierId={supplier}");
        var paid = payments.Single(item => item.Id == paymentId);
        Assert.Equal(("Posted", 14_600m, 400m), (paid.Status, paid.Allocated, paid.Unallocated));
        Assert.All(paid.Allocations, allocation => Assert.True(allocation.Applied));
        Assert.Equal(Date(3, 1), paid.Allocations.Single(item => item.InvoiceId == second).EffectiveDate);
        var journal = await Get<JournalResponse>(data.Approver, $"journals/{paid.JournalId}");
        Assert.Equal([("2100", 15_000m, 0m), ("1130", 0m, 15_000m)], journal.Lines.Select(line => (line.AccountCode, line.Debit, line.Credit)));
        Assert.Equal((0m, 2_800m), ((await Document(data, first)).Open, (await Document(data, second)).Open));

        // Unused credit is set against an open invoice later, never beyond what is left on either side.
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsJsonAsync(Root + "supplier-allocations",
            new AllocateSupplierCreditRequest(paymentId, second, 500m, Date(3, 5)))).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Preparer.PostAsJsonAsync(Root + "supplier-allocations",
            new AllocateSupplierCreditRequest(paymentId, second, 400m, Date(2, 20)))).StatusCode);
        await Post(data.Preparer, "supplier-allocations", new AllocateSupplierCreditRequest(paymentId, second, 400m, Date(3, 5)));
        Assert.Equal(2_400m, (await Document(data, second)).Open);

        // An advance with nothing to settle stays on the supplier as credit.
        var advance = await Post(data.Preparer, "supplier-payments", new CreateSupplierPaymentRequest(data.BookId, supplier, data.Accounts["1130"], null,
            Date(5, 20), "EFT-002", 1_000m, []));
        await Post(data.Approver, $"supplier-payments/{advance}/post", null);

        // Ageing counts documents and allocations from their own dates.
        var early = await Get<AgedPayablesResponse>(data.Approver, $"books/{data.BookId}/aged-payables?asAt={Date(2, 20):yyyy-MM-dd}");
        var earlyRow = Assert.Single(early.Rows);
        Assert.Equal((0m, 3_400m, -3_400m), (earlyRow.Current + earlyRow.Days1To30 + earlyRow.Days31To60 + earlyRow.Days61To90 + earlyRow.Over90,
            earlyRow.UnallocatedCredit, earlyRow.Balance));
        var later = Assert.Single((await Get<AgedPayablesResponse>(data.Approver, $"books/{data.BookId}/aged-payables?asAt={Date(5, 15):yyyy-MM-dd}")).Rows);
        Assert.Equal((0m, 0m, 2_400m, 0m, 0m, 2_400m), (later.Current, later.Days1To30, later.Days31To60, later.Over90, later.UnallocatedCredit, later.Balance));
        var latest = await Get<AgedPayablesResponse>(data.Approver, $"books/{data.BookId}/aged-payables?asAt={Date(6, 29):yyyy-MM-dd}");
        Assert.Equal((2_400m, 1_000m, 1_400m), (latest.Totals.Days61To90, latest.Totals.UnallocatedCredit, latest.Totals.Balance));

        // The statement runs from the opening balance through every posted document to the supplier balance.
        var statement = await Get<SupplierStatementResponse>(data.Approver,
            $"suppliers/{supplier}/statement?from={Date(2, 1):yyyy-MM-dd}&to={Date(12, 31):yyyy-MM-dd}");
        Assert.Equal(11_600m, statement.Opening);
        Assert.Equal([("Payment", -3_400m), ("Invoice", 2_400m), ("Payment", 1_400m)], statement.Lines.Select(line => (line.Kind, line.Balance)));
        Assert.Equal(1_400m, statement.Closing);

        // The subledger agrees with the payables control account.
        var reconciliation = await Get<PayablesReconciliationResponse>(data.Approver,
            $"books/{data.BookId}/payables-reconciliation?asAt={Date(12, 31):yyyy-MM-dd}");
        var row = Assert.Single(reconciliation.Rows);
        Assert.Equal(("2100 Trade payables", 1, 1_400m, 1_400m, 0m), (row.Account, row.Suppliers, row.SubledgerBalance, row.LedgerBalance, row.Difference));
    }

    private async Task<Guid> PostedInvoice(Data data, Guid supplier, string reference, DateOnly date, decimal net)
    {
        var id = await Post(data.Preparer, "supplier-invoices", Invoice(data, supplier, reference, date,
            [new SupplierDocumentLineRequest(data.Accounts["6100"], data.BranchA, "Rent", net, data.Vat16)]));
        await Post(data.Approver, $"supplier-documents/{id}/post", null);
        return id;
    }

    private static CreateSupplierRequest Supplier(Data data, string code)
    {
        return new CreateSupplierRequest(data.BookId, code, "Synthetic supplier " + code, "P051234567X", 30, data.Accounts["6900"], null);
    }

    private static CreateSupplierInvoiceRequest Invoice(Data data, Guid supplier, string reference, DateOnly date,
        IReadOnlyList<SupplierDocumentLineRequest> lines)
    {
        return new CreateSupplierInvoiceRequest(data.BookId, supplier, reference, "ETIMS-" + reference, date, null, "Synthetic expense", lines);
    }

    private static Task<SupplierDocumentResponse> Document(Data data, Guid id)
    {
        return Get<SupplierDocumentResponse>(data.Approver, $"supplier-documents/{id}");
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
        var preparer = Client(tenant, "payables-clerk", Payables);
        var approver = Client(tenant, "payables-approver", Payables);
        var book = await Post(approver, "books", new CreateBookRequest(owner, "MAIN", Year));
        await PostFor<int>(approver, $"books/{book}/tax-codes/kenya-template");
        var codes = await Get<IReadOnlyList<TaxCodeResponse>>(approver, $"books/{book}/tax-codes");
        var accounts = (await Get<IReadOnlyList<AccountResponse>>(approver, $"books/{book}/accounts")).ToDictionary(item => item.Code, item => item.Id);
        return new Data(tenant, preparer, approver, owner, branch, book, accounts, codes.Single(code => code.Code == "VAT16").Id,
            codes.Single(code => code.Code == "EXEMPT").Id);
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

    private sealed record Data(Guid Tenant, HttpClient Preparer, HttpClient Approver, Guid OwnerId, Guid BranchA, Guid BookId, Dictionary<string, Guid> Accounts,
        Guid Vat16, Guid Exempt) : IDisposable
    {
        public void Dispose()
        {
            Preparer.Dispose();
            Approver.Dispose();
        }
    }
}
