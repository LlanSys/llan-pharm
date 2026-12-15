using Fido2NetLib;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using LP.Domain.Shared.Contracts.Settings;
using LP.Tests.Integration.TestFixtures;

namespace LP.Tests.Integration.ApiTests;

/// <summary>The running API takes its passkey domain and origins from the Passkeys section and nowhere else.</summary>
[Collection("Starter API")]
public sealed class PasskeyConfigurationTests(LlanPharmWebApplicationFactory factory)
{
    [Fact]
    public void DevelopmentUsesTheConfiguredWebAddresses()
    {
        var settings = factory.Services.GetRequiredService<IOptions<PasskeySettings>>().Value;
        var effective = factory.Services.GetRequiredService<IOptions<Fido2Configuration>>().Value;

        Assert.True(settings.Enabled);
        Assert.Equal(settings.ServerDomain, effective.RPID);
        Assert.Equal(settings.Origins.Order(StringComparer.Ordinal), effective.Origins.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task AConfiguredDomainReplacesTheLocalOne()
    {
        await using var host = WithPasskeys("app.example.com", "https://app.example.com");
        var effective = host.Services.GetRequiredService<IOptions<Fido2Configuration>>().Value;

        Assert.Equal("app.example.com", effective.RPID);
        Assert.Contains("https://app.example.com", effective.Origins);
    }

    [Theory]
    [InlineData("", "https://app.example.com")]
    [InlineData("app.example.com", "http://app.example.com")]
    public async Task TheApiDoesNotStartWithIncompletePasskeySettings(string domain, string origin)
    {
        await using var host = WithPasskeys(domain, origin);

        var failure = Record.Exception(() => host.Services);

        Assert.NotNull(failure);
        Assert.Contains("Passkeys:ServerDomain", failure.ToString(), StringComparison.Ordinal);
    }

    // UseSetting is visible while services are registered; ConfigureAppConfiguration is applied too late for that.
    private WebApplicationFactory<Program> WithPasskeys(string domain, string origin)
    {
        return factory.WithWebHostBuilder(builder => builder
            .UseSetting("Passkeys:ServerDomain", domain)
            .UseSetting("Passkeys:Origins:0", origin));
    }
}
