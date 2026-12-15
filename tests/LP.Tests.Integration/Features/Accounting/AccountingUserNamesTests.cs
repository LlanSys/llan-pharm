using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using LP.Application.Features.IAM.Users.Contracts.Interfaces;
using LP.Domain.Features.Accounting.Stock.Entities;
using LP.Domain.Features.IAM.Users.Entities;
using LP.Domain.Shared.Contracts.Common;
using LP.Persistence.Features.Accounting.DataContext;
using LP.Persistence.Features.IAM.DataContext;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using LP.SharedKernel.Features.Accounting.Payables.Dtos;
using LP.SharedKernel.Features.Accounting.Stock.Dtos;
using LP.SharedKernel.Features.Accounting.Tax.Dtos;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LP.Tests.Integration.Features.Accounting;

/// <summary>The people who prepared and posted accounting work are shown by name, and never across workspaces.</summary>
[Collection("Starter API")]
public sealed class AccountingUserNamesTests(LlanPharmWebApplicationFactory factory)
{
    private const string Root = "/api/v1/accounting/";
    private const string Accountant = "accounting.view,accounting.configure,accounting.prepare_journals,accounting.post_journals,"
        + "accounting.prepare_payables,accounting.post_payables";
    private const string PreparerName = "Achieng Preparer";
    private const string ApproverName = "Baraka Approver";
    private const string Unknown = "Unknown user";
    private static readonly int Year = TimeProvider.System.GetUtcNow().Year;

    [Fact]
    public async Task NamesResolveOnlyForAccountsOfTheCurrentWorkspace()
    {
        var tenant = Guid.CreateVersion7();
        var otherTenant = Guid.CreateVersion7();
        var active = await Account(tenant, "Achieng", "Preparer");
        var former = await Account(tenant, "Wanjiru", "Former", deleted: true);
        var unnamed = await Account(tenant, "", "");
        var foreign = await Account(otherTenant, "Zawadi", "Elsewhere");
        var missing = Guid.CreateVersion7().ToString("D");

        var names = await Names(tenant, active, active, former, unnamed, foreign, missing, ICurrentActorProvider.SystemActor);

        Assert.Equal(6, names.Count);
        Assert.Equal((PreparerName, "Wanjiru Former", Unknown), (names[active], names[former], names[unnamed]));
        Assert.Equal((Unknown, Unknown, "System"), (names[foreign], names[missing], names[ICurrentActorProvider.SystemActor]));

        // The same ids seen from the other workspace resolve the other way round.
        var reversed = await Names(otherTenant, active, former, foreign);
        Assert.Equal((Unknown, Unknown, "Zawadi Elsewhere"), (reversed[active], reversed[former], reversed[foreign]));
        Assert.Empty(await Names(tenant));
    }

    [Fact]
    public async Task AViewerSeesWhoPreparedAndPostedEveryAccountingDocument()
    {
        var tenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant, "Accounting");
        var preparerId = await Account(tenant, "Achieng", "Preparer");
        var approverId = await Account(tenant, "Baraka", "Approver");
        var foreignId = await Account(Guid.CreateVersion7(), "Zawadi", "Elsewhere");
        using var stock = Client(tenant, "catalog-clerk", "branches.view,branches.manage,catalog.view,catalog.manage,catalog.approve");
        using var preparer = Client(tenant, preparerId, Accountant);
        using var approver = Client(tenant, approverId, Accountant);
        using var foreignActor = Client(tenant, foreignId, Accountant);
        // No user-administration permission: the names must not depend on one.
        using var viewer = Client(tenant, await Account(tenant, "Neema", "Viewer"), "accounting.view");

        var owner = await Send<Guid>(stock, "/api/v1/operations/stock/owners", new CreateLegalOwnerRequest("OWNER", "Synthetic pharmacy owner", "TEST-REG"));
        var branch = (await Send<BranchResponse>(stock, "/api/v1/operations/branches", new CreateBranchRequest("BRA", "BRA"))).Id;
        await Send<Guid>(stock, $"/api/v1/operations/stock/branches/{branch}/owner", new BindBranchOwnerRequest(owner, "Africa/Nairobi"));
        var book = await Post(approver, "books", new CreateBookRequest(owner, "MAIN", Year));
        await Send<int>(approver, Root + $"books/{book}/tax-codes/kenya-template", null);
        var accounts = (await Get<IReadOnlyList<AccountResponse>>(viewer, $"books/{book}/accounts")).ToDictionary(item => item.Code, item => item.Id);
        var vat16 = (await Get<IReadOnlyList<TaxCodeResponse>>(viewer, $"books/{book}/tax-codes")).Single(code => code.Code == "VAT16").Id;

        // Journals, in the list and opened.
        var journal = await Post(preparer, "journals", Journal(book, accounts, branch, "Bank charges"));
        Assert.Equal((preparerId, PreparerName, null, null), People(await OpenJournal(viewer, journal)));
        await Post(approver, $"journals/{journal}/post", null);
        var listed = (await Get<LedgerPage<JournalSummaryResponse>>(viewer, $"books/{book}/journals")).Items.Single(item => item.Id == journal);
        Assert.Equal((preparerId, PreparerName, approverId, ApproverName), People(listed));
        Assert.Equal(People(listed), People(await OpenJournal(viewer, journal)));

        // An actor whose account belongs to another workspace is never named.
        var foreignJournal = await Post(foreignActor, "journals", Journal(book, accounts, branch, "Prepared by an outside account"));
        Assert.Equal(Unknown, (await OpenJournal(viewer, foreignJournal)).CreatedByName);

        // Supplier invoices, credit notes and payments.
        var supplier = await Post(preparer, "suppliers",
            new CreateSupplierRequest(book, "SUP-1", "Synthetic supplier", "P051234567X", 30, accounts["6900"], null));

        SupplierDocumentLineRequest[] lines = [new(accounts["6100"], branch, "Rent", 1_000m, vat16)];
        var invoice = await Post(preparer, "supplier-invoices",
            new CreateSupplierInvoiceRequest(book, supplier, "INV-1", "ETIMS-1", Date(3, 1), null, "Rent", lines));

        await Post(approver, $"supplier-documents/{invoice}/post", null);
        var credit = await Post(preparer, "supplier-credit-notes", new CreateSupplierCreditNoteRequest(invoice, "CN-1", "ETIMS-2", Date(3, 2),
            "Overcharged", [lines[0] with { NetAmount = 100m }]));

        await Post(approver, $"supplier-documents/{credit}/post", null);
        var payment = await Post(preparer, "supplier-payments",
            new CreateSupplierPaymentRequest(book, supplier, accounts["1130"], null, Date(3, 3), "PAY-1", 500m, [new AllocationLineRequest(invoice, 500m)]));

        await Post(approver, $"supplier-payments/{payment}/post", null);
        var documents = await Get<IReadOnlyList<SupplierDocumentResponse>>(viewer, $"books/{book}/supplier-documents");
        Assert.Equal(2, documents.Count);
        Assert.All(documents, item => Assert.Equal((PreparerName, ApproverName), (item.CreatedByName, item.PostedByName)));
        Assert.Equal(PreparerName, (await Get<SupplierDocumentResponse>(viewer, $"supplier-documents/{invoice}")).CreatedByName);
        var paid = Assert.Single(await Get<IReadOnlyList<SupplierPaymentResponse>>(viewer, $"books/{book}/supplier-payments"));
        Assert.Equal((PreparerName, ApproverName), (paid.CreatedByName, paid.PostedByName));

        // VAT adjustments and settlements, also on the summary, and the KRA confirmation of a tax code.
        var adjustment = await Post(preparer, "vat-adjustments",
            new CreateVatAdjustmentRequest(book, "Input", false, 20m, accounts["6900"], branch, Date(3, 20), "Apportioned to exempt sales"));

        await Post(approver, $"vat-adjustments/{adjustment}/post", null);
        var adjusted = Assert.Single(await Get<IReadOnlyList<VatAdjustmentResponse>>(viewer, $"books/{book}/vat-adjustments"));
        Assert.Equal((PreparerName, ApproverName), (adjusted.CreatedByName, adjusted.PostedByName));
        var march = (await Get<IReadOnlyList<PeriodResponse>>(viewer, $"books/{book}/periods")).Single(item => item.Year == Year && item.Number == 3).Id;
        var settlement = await Post(preparer, "vat-settlements", new PrepareVatSettlementRequest(book, march));
        await Post(approver, $"vat-settlements/{settlement}/post", null);
        var settled = Assert.Single(await Get<IReadOnlyList<VatSettlementResponse>>(viewer, $"books/{book}/vat-settlements"));
        Assert.Equal((PreparerName, ApproverName), (settled.CreatedByName, settled.PostedByName));
        Assert.Equal(settled, (await Get<VatSummaryResponse>(viewer, $"books/{book}/vat-summary?periodId={march}")).Settlement);
        await Post(approver, $"tax-codes/{vat16}/confirm-kra", null);
        var codes = await Get<IReadOnlyList<TaxCodeResponse>>(viewer, $"books/{book}/tax-codes");
        Assert.Equal(ApproverName, codes.Single(code => code.Id == vat16).KraConfirmedByName);
        Assert.Null(codes.First(code => !code.KraConfirmed).KraConfirmedByName);

        // Stock write-downs. The stock behind one does not matter here, so the draft is stored directly; the audit stamp then
        // records "System", and the preparer is set afterwards.
        await using (var scope = Scope(tenant))
        {
            var db = scope.ServiceProvider.GetRequiredService<AccountingDBContext>();
            var draft = new StockWriteDown(book, owner, branch, Guid.CreateVersion7(), "Synthetic product", 10m, Date(3, 21), "Near expiry",
                preparerId)
            {
                TenantId = tenant
            };

            db.Add(draft);
            await db.SaveChangesAsync();
            Assert.Equal("System", Assert.Single(await Get<IReadOnlyList<WriteDownResponse>>(viewer, $"books/{book}/write-downs")).CreatedByName);
            Assert.Equal(1, await db.Set<StockWriteDown>().Where(item => item.TenantId == tenant && item.Id == draft.Id)
                .ExecuteUpdateAsync(row => row.SetProperty(item => item.CreatedBy, preparerId)));
        }
        var writeDown = Assert.Single(await Get<IReadOnlyList<WriteDownResponse>>(viewer, $"books/{book}/write-downs"));
        Assert.Equal((preparerId, PreparerName, null), (writeDown.CreatedBy, writeDown.CreatedByName, writeDown.PostedByName));
    }

    private static (string, string, string?, string?) People(JournalSummaryResponse row)
    {
        return (row.CreatedBy, row.CreatedByName, row.PostedBy, row.PostedByName);
    }

    private static async Task<JournalSummaryResponse> OpenJournal(HttpClient client, Guid id)
    {
        return (await Get<JournalResponse>(client, $"journals/{id}")).Summary;
    }

    private static CreateJournalRequest Journal(Guid book, Dictionary<string, Guid> accounts, Guid branch, string narration)
    {
        return new CreateJournalRequest(book, "Manual", Date(3, 1), false, narration,
            [new JournalLineRequest(accounts["6100"], branch, 10m, 0m, null), new JournalLineRequest(accounts["1130"], null, 0m, 10m, null)]);
    }

    private static DateOnly Date(int month, int day)
    {
        return new DateOnly(Year, month, day);
    }

    private AsyncServiceScope Scope(Guid tenant)
    {
        var scope = factory.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IWorkspaceTenantOverride>().TenantId = tenant;
        return scope;
    }

    private async Task<IReadOnlyDictionary<string, string>> Names(Guid tenant, params string[] ids)
    {
        await using var scope = Scope(tenant);
        return await scope.ServiceProvider.GetRequiredService<IAccountDisplayNames>().FindAsync(ids, CancellationToken.None);
    }

    private async Task<string> Account(Guid tenant, string firstName, string lastName, bool deleted = false)
    {
        var id = Guid.CreateVersion7().ToString("D");
        await using var scope = Scope(tenant);
        var db = scope.ServiceProvider.GetRequiredService<IamDBContext>();
        var user = new AppUser
        {
            Id = id,
            TenantId = tenant,
            UserName = id,
            NormalizedUserName = id.ToUpperInvariant(),
            Email = id + "@example.test",
            NormalizedEmail = id.ToUpperInvariant() + "@EXAMPLE.TEST",
            FirstName = firstName,
            LastName = lastName,
            IsActive = !deleted,
            EmailConfirmed = true,
            TwoFactorEnabled = true,
            SecurityStamp = Guid.CreateVersion7().ToString("D"),
            CreatedBy = "names-test"
        };

        if (deleted)
        {
            user.MarkAsDeleted("names-test", TimeProvider.System.GetUtcNow());
        }

        db.Users.Add(user);
        await db.SaveChangesAsync();
        return id;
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

    private static Task<Guid> Post(HttpClient client, string route, object? body)
    {
        return Send<Guid>(client, Root + route, body);
    }

    private static async Task<T> Send<T>(HttpClient client, string route, object? body)
    {
        using var response = body is null ? await client.PostAsync(route, null) : await client.PostAsJsonAsync(route, body);
        Assert.True(response.IsSuccessStatusCode, $"{route} {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<AppResponse<T>>())!.Data!;
    }

    private static async Task<T> Get<T>(HttpClient client, string route)
    {
        using var response = await client.GetAsync(Root + route);
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{route} {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<AppResponse<T>>())!.Data!;
    }
}
