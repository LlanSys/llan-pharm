using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using LP.Domain.Features.IAM.Users.Entities;
using LP.Domain.Shared.Contracts.Common;
using LP.Persistence.Features.IAM.DataContext;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.IAM.Users.Dtos;
using LP.Tests.Integration.TestFixtures;

namespace LP.Tests.Integration.ApiTests;

/// <summary>
/// Passkey sign-in finds the account from the typed "Username or email" through the real API and database, the same
/// way password sign-in does.
/// </summary>
[Collection("Starter API")]
public sealed class PasskeySignInTests(LlanPharmWebApplicationFactory factory)
{
    private const string Auth = "/api/v1/iam/auth";

    [Fact]
    public async Task TypedUserNameOrEmailFindsThePasskeyOwnerAndAUserNameWinsOverAnotherAccountsEmail()
    {
        var tenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant);
        await using var scope = factory.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        services.GetRequiredService<IWorkspaceTenantOverride>().TenantId = tenant;
        var emailed = await CreateUserAsync(services, tenant, "passkey-emailed");
        var named = await CreateUserAsync(services, tenant, "passkey-named");
        var emailedPasskey = await AddCredentialAsync(services, emailed);
        var namedPasskey = await AddCredentialAsync(services, named);
        await using var unlimited = WithoutRateLimiting();
        using var anonymous = Anonymous(unlimited, tenant);

        // Finding the owner's passkey takes sign-in as far as signature verification (which the fake assertion fails).
        foreach (var typed in new[] { emailed.UserName!, emailed.UserName!.ToUpperInvariant(), emailed.Email!, $" {emailed.Email!.ToUpperInvariant()} " })
        {
            Assert.Equal("Passkey validation failed.", await PasskeySignInMessageAsync(anonymous, typed, emailedPasskey));
        }

        using var unknown = await anonymous.PostAsJsonAsync($"{Auth}/passkey/login/options",
            new RequestPasskeyLoginOptionsRequest($"nobody-{Guid.CreateVersion7():N}@example.test"));

        Assert.False(unknown.IsSuccessStatusCode);
        Assert.Equal("Invalid login attempt.", await ProblemDetailAsync(unknown));

        // Another account takes that email as its user name: the typed text now means the account named so.
        var users = services.GetRequiredService<UserManager<AppUser>>();
        Assert.True((await users.SetUserNameAsync(named, emailed.Email)).Succeeded);

        Assert.Equal("Passkey validation failed.", await PasskeySignInMessageAsync(anonymous, emailed.Email, namedPasskey));
        Assert.Equal("Invalid login attempt.", await PasskeySignInMessageAsync(anonymous, emailed.Email, emailedPasskey));
    }

    // Passkey sign-in shares the LoginPolicy budget. Use a host without rate limiting so these attempts don't
    // queue other tests' sign-ins in the shared host past their client timeout.
    private WebApplicationFactory<Program> WithoutRateLimiting()
    {
        return factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RateLimiting:Enabled"] = "false"
            })));
    }

    private static HttpClient Anonymous(WebApplicationFactory<Program> host, Guid tenant)
    {
        var client = host.CreateClient(new()
        {
            HandleCookies = false
        });

        client.DefaultRequestHeaders.Add("X-Tenant-Id", tenant.ToString());
        return client;
    }

    private static async Task<AppUser> CreateUserAsync(IServiceProvider services, Guid tenant, string prefix)
    {
        var name = $"{prefix}-{Guid.CreateVersion7():N}";
        var user = AppUser.CreateSystemUser(DateTimeOffset.UnixEpoch, tenant, name, name + "@example.test", "test");
        user.IsActive = true;
        user.EmailConfirmed = true;
        Assert.True((await services.GetRequiredService<UserManager<AppUser>>().CreateAsync(user)).Succeeded);
        return user;
    }

    private static async Task<Fido2Credential> AddCredentialAsync(IServiceProvider services, AppUser user)
    {
        var credential = new Fido2Credential
        {
            UserId = user.Id,
            TenantId = user.TenantId,
            CredentialId = Guid.CreateVersion7().ToByteArray(),
            UserHandle = Encoding.UTF8.GetBytes(user.Id),
            PublicKey = [1, 2, 3],
            CredType = "public-key",
            RegDate = DateTimeOffset.UtcNow,
            CreatedBy = user.Id
        };

        var iam = services.GetRequiredService<IamDBContext>();
        iam.Fido2Credentials.Add(credential);
        await iam.SaveChangesAsync();
        return credential;
    }

    private static async Task<string?> PasskeySignInMessageAsync(HttpClient anonymous, string? username, Fido2Credential credential)
    {
        using var optionsResponse = await anonymous.PostAsJsonAsync($"{Auth}/passkey/login/options",
            new RequestPasskeyLoginOptionsRequest(username));

        var options = await optionsResponse.Content.ReadFromJsonAsync<AppResponse<PasskeyLoginOptionsResponse>>();
        Assert.True(options!.IsSuccess, options.Message);
        var id = WebEncoders.Base64UrlEncode(credential.CredentialId);
        var assertion = JsonSerializer.SerializeToElement(new
        {
            id,
            rawId = id,
            type = "public-key",
            response = new
            {
                authenticatorData = "AA",
                clientDataJSON = "AA",
                signature = "AA",
                userHandle = "AA"
            }
        });

        using var login = await anonymous.PostAsJsonAsync($"{Auth}/passkey/login",
            new LoginWithPasskeyRequest(username, options.Data!.CorrelationId, assertion));

        Assert.False(login.IsSuccessStatusCode);
        return await ProblemDetailAsync(login);
    }

    private static async Task<string?> ProblemDetailAsync(HttpResponseMessage response)
    {
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return problem.RootElement.TryGetProperty("detail", out var detail) ? detail.GetString() : null;
    }
}
