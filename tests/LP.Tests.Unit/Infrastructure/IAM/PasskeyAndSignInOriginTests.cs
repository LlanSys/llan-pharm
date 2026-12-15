using LP.Domain.Shared.Contracts.Settings;
using LP.Infrastructure.Extensions;

namespace LP.Tests.Unit.Infrastructure.IAM;

/// <summary>
/// Passkeys used to be hard-coded to localhost and Visual Studio ports, so registration failed from the Docker web
/// app and could never work on a real host. They now come from configuration, which must be complete, and each local
/// app can have its own *.localhost web host for separate passkeys.
/// </summary>
public sealed class PasskeyAndSignInOriginTests
{
    [Fact]
    public void EnabledPasskeysNeedADomainAndValidOrigins()
    {
        Assert.False(DependencyInjection.IsValidPasskeySettings(new PasskeySettings { Enabled = true }));
        Assert.False(DependencyInjection.IsValidPasskeySettings(new PasskeySettings { Enabled = true, ServerDomain = "app.example.com" }));
        Assert.False(DependencyInjection.IsValidPasskeySettings(new PasskeySettings
        {
            Enabled = true,
            ServerDomain = "app.example.com",
            Origins = ["http://app.example.com"]
        }));

        Assert.True(DependencyInjection.IsValidPasskeySettings(new PasskeySettings
        {
            Enabled = true,
            ServerDomain = "app.example.com",
            Origins = ["https://app.example.com"]
        }));

        Assert.True(DependencyInjection.IsValidPasskeySettings(new PasskeySettings
        {
            Enabled = true,
            ServerDomain = "llanpharm.localhost",
            Origins = ["http://llanpharm.localhost:8181"]
        }));

        Assert.True(DependencyInjection.IsValidPasskeySettings(new PasskeySettings { Enabled = false }));
    }

    [Theory]
    [InlineData("http://localhost:8181", true)]
    [InlineData("http://llanpharm.localhost:8181", true)]
    [InlineData("https://app.example.com", true)]
    [InlineData("http://app.example.com", false)]
    [InlineData("http://llanpharm.localhost:8181/iam", false)]
    public void ExternalSignInAcceptsHttpsOrLocalHttpOrigins(string origin, bool accepted)
    {
        Assert.Equal(accepted, DependencyInjection.IsExternalOrigin(origin));
    }
}
