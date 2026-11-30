using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using LP.Application.Features.Operations.StockAuthority;
using LP.Application.Features.Operations.StockAuthority.Contracts;
using LP.Domain.Features.Operations.StockAuthority.Entities;
using LP.Infrastructure.Features.Operations.StockAuthority;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
namespace LP.Tests.Unit.Domain.Operations;

public sealed class StockAuthorityInvariantTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 30, 6, 0, 0, TimeSpan.Zero);
    [Fact]
    public void WindowHasFixedTwelveHourCeilingAndCannotSlide()
    {
        var window = Window(720);
        Assert.Equal(Start.AddHours(12), window.ExpiresAt);
        Assert.True(window.IsOpenAt(Start.AddHours(11)));
        Assert.False(window.IsOpenAt(Start.AddHours(12)));
        Assert.Throws<ArgumentOutOfRangeException>(() => Window(721));
        Assert.Throws<ArgumentOutOfRangeException>(() => Window(0));
        window.CloseUnused("reviewer", "No allocations issued", Start.AddHours(1));
        Assert.False(window.IsOpenAt(Start.AddHours(2)));
        Assert.Equal(Start.AddHours(12), window.ExpiresAt);
    }
    [Fact]
    public void RevocationDoesNotReturnUnknownStock()
    {
        var allocation = Allocation(10, Start.AddHours(12));
        allocation.Revoke("reviewer", "Device unavailable", Start.AddHours(1));
        allocation.Revoke("other", "Different reason", Start.AddHours(2));
        Assert.Equal(10, allocation.Quantity);
        Assert.Equal("Device unavailable", allocation.RevocationReason);
        Assert.Equal("reviewer", allocation.RevokedBy);
        Assert.Throws<ArgumentOutOfRangeException>(() => Allocation(0, Start.AddHours(1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => Allocation(1, Start.AddHours(13)));
    }
    [Fact]
    public void SigningIsDisabledUnlessExplicitlyConfigured()
    {
        var service = Crypto(new StockAuthoritySettings());
        Assert.False(service.Configured);
        Assert.Throws<InvalidOperationException>(() => service.Sign(new { Quantity = 10 }));
    }
    [Fact]
    public void SignatureCoversExactPayloadAndUsesSeparatePublicVerificationKey()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var settings = Settings(key);
        var service = Crypto(settings);
        var signed = service.Sign(new
        {
            Quantity = 10,
            DeviceId = Guid.CreateVersion7()
        });

        var payload = Convert.FromBase64String(signed.Payload);
        var signature = Convert.FromBase64String(signed.Signature);
        Assert.Equal(64, signature.Length);
        Assert.True(key.VerifyData(payload, signature, HashAlgorithmName.SHA256,
            DSASignatureFormat.IeeeP1363FixedFieldConcatenation));

        payload[0] ^= 1;
        Assert.False(key.VerifyData(payload, signature, HashAlgorithmName.SHA256,
            DSASignatureFormat.IeeeP1363FixedFieldConcatenation));

        Assert.Equal(Convert.ToBase64String(key.ExportSubjectPublicKeyInfo()), service.VerificationKeys[settings.KeyId]);
    }
    [Fact]
    public void InvalidOrConflictingSigningMaterialFailsClosed()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var other = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var settings = Settings(key);
        settings.VerificationKeys[settings.KeyId] = Convert.ToBase64String(other.ExportSubjectPublicKeyInfo());
        var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => Crypto(settings));
        Assert.IsType<OptionsValidationException>(error.InnerException);
        Assert.DoesNotContain(settings.PrivateKeyPkcs8, error.InnerException!.Message);
    }
    [Fact]
    public void ChallengeIsTenantDeviceInstallationPageAndTimeBound()
    {
        var service = Crypto(new StockAuthoritySettings());
        var tenant = Guid.CreateVersion7();
        var request = new AllocationChallengeRequest(Guid.CreateVersion7(), Guid.CreateVersion7(), 3);
        var challenge = service.Challenge(tenant, request, Start);
        var download = new DownloadAllocationsRequest(request.DeviceId, request.InstallationId, 3, challenge, "");
        Assert.True(service.VerifyChallenge(tenant, download, Start.AddSeconds(1)));
        var scoped = request with
        {
            WindowId = Guid.CreateVersion7()
        };

        var scopedProof = new DownloadAllocationsRequest(request.DeviceId, request.InstallationId, 3,
            service.Challenge(tenant, scoped, Start), "", scoped.WindowId);

        Assert.True(service.VerifyChallenge(tenant, scopedProof, Start));
        Assert.False(service.VerifyChallenge(tenant, scopedProof with
        {
            WindowId = null
        }, Start));

        Assert.False(service.VerifyChallenge(tenant, download with
        {
            WindowId = scoped.WindowId
        }, Start));

        Assert.False(service.VerifyChallenge(Guid.CreateVersion7(), download, Start));
        Assert.False(service.VerifyChallenge(tenant, download with
        {
            DeviceId = Guid.CreateVersion7()
        }, Start));

        Assert.False(service.VerifyChallenge(tenant, download with
        {
            InstallationId = Guid.CreateVersion7()
        }, Start));

        Assert.False(service.VerifyChallenge(tenant, download with
        {
            Page = 4
        }, Start));

        Assert.False(service.VerifyChallenge(tenant, download, Start.AddMinutes(2)));
        Assert.False(service.VerifyChallenge(tenant, download, Start.AddSeconds(-1)));
        Assert.False(service.VerifyChallenge(tenant, download with
        {
            Challenge = challenge + "tampered"
        }, Start));
    }
    [Fact]
    public void DeviceProofRejectsWrongKeyTenantPageAndChangedChallenge()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var other = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var tenant = Guid.CreateVersion7();
        var request = new DownloadAllocationsRequest(Guid.CreateVersion7(), Guid.CreateVersion7(), 3, "protected-challenge", "");
        var message = $"llanpharm-stock-read-v1\n{tenant:D}\n{request.DeviceId:D}\n{request.InstallationId:D}\n3\n{request.Challenge}";
        request = request with
        {
            Signature = Convert.ToBase64String(key.SignData(Encoding.UTF8.GetBytes(message),
            HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation))
        };

        var publicKey = Convert.ToBase64String(key.ExportSubjectPublicKeyInfo());
        Assert.True(StockAuthorityProof.Verify(tenant, request, publicKey));
        Assert.False(StockAuthorityProof.Verify(tenant, request, Convert.ToBase64String(other.ExportSubjectPublicKeyInfo())));
        Assert.False(StockAuthorityProof.Verify(Guid.CreateVersion7(), request, publicKey));
        Assert.False(StockAuthorityProof.Verify(tenant, request with
        {
            Page = 4
        }, publicKey));

        Assert.False(StockAuthorityProof.Verify(tenant, request with
        {
            InstallationId = Guid.CreateVersion7()
        }, publicKey));

        Assert.False(StockAuthorityProof.Verify(tenant, request with
        {
            Challenge = "changed"
        }, publicKey));

        Assert.False(StockAuthorityProof.Verify(tenant, request with
        {
            Signature = "invalid"
        }, publicKey));
    }
    [Fact]
    public async Task WriteSyntheticBrowserInteroperabilityFixture()
    {
        using var server = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var device = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var crypto = Crypto(Settings(server));
        var tenant = Guid.CreateVersion7();
        var branch = Guid.CreateVersion7();
        var deviceId = Guid.CreateVersion7();
        var installation = Guid.CreateVersion7();
        var publicKey = Convert.ToBase64String(device.ExportSubjectPublicKeyInfo());
        var payload = new StockAllocationPayload(1, "stock-budget-only", Guid.CreateVersion7(), Guid.CreateVersion7(),
            tenant, Guid.CreateVersion7(), branch, deviceId, installation, StockAuthorityProof.KeyHash(publicKey),
            Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), 40, "Synthetic budget", "each", "TEST-LOT",
            new DateOnly(2027, 1, 1), Start, Start.AddHours(12), "pilot-12h-v1");

        var packet = crypto.Sign(new AllocationDeliveryPayload(1, "stock-allocation-delivery", tenant, branch,
            deviceId, installation, StockAuthorityProof.RequestHash("synthetic-challenge"), Start, 0, false,
            [new AllocationDeliveryItem(crypto.Sign(payload), "Issued")]));

        var root = new DirectoryInfo(AppContext.BaseDirectory);

        while (root is not null && !File.Exists(Path.Combine(root.FullName, "LlanPharm.slnx")))
        {
            root = root.Parent;
        }
        Assert.NotNull(root);
        var output = Path.Combine(root.FullName, "tmp", "verification", "authority");
        Directory.CreateDirectory(output);
        var data = new
        {
            Scope = new
            {
                TenantId = tenant,
                BranchId = branch,
                DeviceId = deviceId,
                InstallationId = installation
            },
            PublicKey = publicKey,
            // Ephemeral synthetic device key only, imported non-exportably by the browser test.
            DevicePrivateKey = Convert.ToBase64String(device.ExportPkcs8PrivateKey()),
            ServerMs = Start.ToUnixTimeMilliseconds(),
            Response = new AllocationDeliveryResponse(crypto.VerificationKeys, packet)
        };

        await File.WriteAllTextAsync(Path.Combine(output, "browser-fixture.json"),
            JsonSerializer.Serialize(data, JsonOptions));
    }

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static StockAuthorityWindow Window(int minutes)
    {
        return new(Guid.CreateVersion7(), Guid.CreateVersion7(),
        Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "SHIFT", "{}", "actor", Start, minutes);
    }

    private static StockAllocation Allocation(long quantity, DateTimeOffset expires)
    {
        return new(Guid.CreateVersion7(),
            Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), quantity, "REF", "{}", "actor", "key", "payload", "signature", Start, expires);
    }

    private static StockAuthoritySettings Settings(ECDsa key)
    {
        return new()
        {
            Enabled = true,
            KeyId = "synthetic-test-key",
            PrivateKeyPkcs8 = Convert.ToBase64String(key.ExportPkcs8PrivateKey())
        };
    }

    private static IStockAuthorityCryptography Crypto(StockAuthoritySettings settings)
    {
        var type = typeof(StockAuthoritySettings).Assembly.GetType(
            "LP.Infrastructure.Features.Operations.StockAuthority.StockAuthorityCryptography", true)!;

        return (IStockAuthorityCryptography)Activator.CreateInstance(type, Options.Create(settings), new EphemeralDataProtectionProvider())!;
    }
}
