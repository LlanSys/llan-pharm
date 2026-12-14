using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Shared.Contracts.Common;
using LP.Persistence.Features.Accounting.DataContext;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LP.Tests.Integration.Features.Accounting;

/// <summary>A book opened before a posting role existed shows the gap and catches up from the pharmacy chart without losing its own choices.</summary>
[Collection("Starter API")]
public sealed class AccountingPostingRoleTests(LlanPharmWebApplicationFactory factory)
{
    private const string Root = "/api/v1/accounting/";
    private const string Accountant = "accounting.view,accounting.configure,accounting.prepare_journals,accounting.post_journals,accounting.manage_periods";
    private static readonly string[] Missing = ["inventory-in-transit", "sales-standard-rated", "sales-zero-rated", "sales-exempt", "sales-non-medicine"];

    [Fact]
    public async Task AnOlderBookShowsUnmappedRolesAndCompletesThemFromTheChart()
    {
        var tenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant, "Accounting");
        using var stock = Client(tenant, "catalog-clerk", "branches.view,branches.manage");
        using var accountant = Client(tenant, "accountant", Accountant);
        using var viewer = Client(tenant, "viewer", "accounting.view");
        var owner = await Send<Guid>(stock, "/api/v1/operations/stock/owners", new CreateLegalOwnerRequest("OWNER", "Synthetic pharmacy owner", "TEST-REG"));
        var book = await Send<Guid>(accountant, Root + "books", new CreateBookRequest(owner, "MAIN", TimeProvider.System.GetUtcNow().Year));

        var complete = await Get<IReadOnlyList<PostingRoleResponse>>(accountant, $"books/{book}/posting-roles");
        Assert.All(complete, role => Assert.NotNull(role.AccountId));
        Assert.Equal("1320", Assert.Single(complete, role => role.Role == "inventory-in-transit").AccountCode);

        // Make it look like a book opened in Phase 1: no in-transit account, no sales roles, and an owner who retired 4110.
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            scope.ServiceProvider.GetRequiredService<IWorkspaceTenantOverride>().TenantId = tenant;
            var db = scope.ServiceProvider.GetRequiredService<AccountingDBContext>();
            await db.Set<PostingRoleMapping>().Where(mapping => Missing.Contains(mapping.Role)).ExecuteDeleteAsync();
            await db.Set<LedgerAccount>().Where(account => account.Code == "1320").ExecuteDeleteAsync();
            await db.Set<LedgerAccount>().Where(account => account.Code == "4110").ExecuteUpdateAsync(set => set.SetProperty(account => account.IsActive, false));
        }

        var roles = await Get<IReadOnlyList<PostingRoleResponse>>(viewer, $"books/{book}/posting-roles");
        var unmapped = roles.Where(role => role.AccountId is null).ToArray();
        Assert.Equal(Missing.Order(StringComparer.Ordinal), unmapped.Select(role => role.Role));
        Assert.All(unmapped, role => Assert.Null(role.Id));
        Assert.Equal("4110", Assert.Single(unmapped, role => role.Role == "sales-zero-rated").TemplateAccountCode);

        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsync(Root + $"books/{book}/posting-roles/complete", null)).StatusCode);
        var result = await Send<PostingRoleTemplateResponse>(accountant, Root + $"books/{book}/posting-roles/complete", null);
        Assert.Equal(["inventory-in-transit", "sales-exempt", "sales-non-medicine", "sales-standard-rated"], result.Mapped.Order(StringComparer.Ordinal));
        Assert.Equal(["1320 Stock in transit"], result.AccountsCreated);
        Assert.Contains("sales-zero-rated", Assert.Single(result.Skipped), StringComparison.Ordinal);

        roles = await Get<IReadOnlyList<PostingRoleResponse>>(viewer, $"books/{book}/posting-roles");
        Assert.Equal("sales-zero-rated", Assert.Single(roles, role => role.AccountId is null).Role);
        Assert.Equal("1320", Assert.Single(roles, role => role.Role == "inventory-in-transit").AccountCode);
        var created = Assert.Single(await Get<IReadOnlyList<AccountResponse>>(viewer, $"books/{book}/accounts"), account => account.Code == "1320");
        Assert.True(created.IsControl);

        // A second run changes nothing: the owner decides what the retired account's role uses.
        var again = await Send<PostingRoleTemplateResponse>(accountant, Root + $"books/{book}/posting-roles/complete", null);
        Assert.Empty(again.Mapped);
        Assert.Empty(again.AccountsCreated);
        Assert.Single(again.Skipped);

        var other = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(other, "Accounting");
        using var foreign = Client(other, "foreign", Accountant);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.GetAsync(Root + $"books/{book}/posting-roles")).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.PostAsync(Root + $"books/{book}/posting-roles/complete", null)).StatusCode);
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

    private static async Task<T> Send<T>(HttpClient client, string route, object? body)
    {
        using var response = body is null ? await client.PostAsync(route, null) : await client.PostAsJsonAsync(route, body);
        Assert.True(response.IsSuccessStatusCode, $"{route} {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<AppResponse<T>>())!.Data!;
    }

    private static async Task<T> Get<T>(HttpClient client, string route)
    {
        using var response = await client.GetAsync(Root + route);
        Assert.True(response.IsSuccessStatusCode, $"{route} {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<AppResponse<T>>())!.Data!;
    }
}
