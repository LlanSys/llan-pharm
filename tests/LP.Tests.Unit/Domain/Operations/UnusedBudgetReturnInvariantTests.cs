using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LP.Application.Features.Operations.StockAuthority;
using LP.Domain.Features.Operations.StockAuthority.Entities;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
namespace LP.Tests.Unit.Domain.Operations;

public sealed class UnusedBudgetReturnInvariantTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 30, 6, 0, 0, TimeSpan.Zero);
    private static readonly Guid Tenant = Guid.Parse("0194f703-0000-7000-8000-000000000010");
    private static StockSignedEnvelope Sign<T>(ECDsa key, T payload)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(payload, JsonSerializerOptions.Web);
        return new("return-fixture-key", Convert.ToBase64String(bytes), Convert.ToBase64String(key.SignData(bytes,
            HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation)));
    }
    private static StockAllocationPayload Budget(ECDsa device)
    {
        var publicKey = Convert.ToBase64String(device.ExportSubjectPublicKeyInfo());
        return new(1, "stock-budget-only", Guid.CreateVersion7(), Guid.CreateVersion7(), Tenant,
            Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(),
            StockAuthorityProof.KeyHash(publicKey), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(),
            40, "Unused synthetic stock", "each", "RETURN-LOT", new DateOnly(2030, 12, 31), Start, Start.AddHours(12), "pilot-12h-v1");
    }
    private static UnusedBudgetReturnProof Proof()
    {
        return new(Guid.CreateVersion7(), Guid.CreateVersion7(),
        Guid.CreateVersion7(), Guid.CreateVersion7(), new string('A', 64), 1, "synthetic-challenge", "");
    }

    private static UnusedBudgetReturnProof SignProof(ECDsa key, UnusedBudgetReturnProof proof)
    {
        return proof with
        {
            Signature = Convert.ToBase64String(key.SignData(Encoding.UTF8.GetBytes(
            StockBudgetReturnProtocol.Frame(Tenant, proof)), HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation))
        };
    }
    [Fact]
    public void ManifestHasStableWireVectorAndRejectsDuplicateOrUnboundedSets()
    {
        var first = Guid.Parse("0194f703-0000-7000-8000-000000000001");
        var second = Guid.Parse("0194f703-0000-7000-8000-000000000002");
        Assert.Equal("A7711316B1F3F287FC86F3438CA3CF814607ADAF11397D8E3EF74C91E559BC92", StockBudgetReturnProtocol.Manifest([second, first]));
        Assert.Equal(StockBudgetReturnProtocol.Manifest([first, second]), StockBudgetReturnProtocol.Manifest([second, first]));
        Assert.Throws<ArgumentException>(() => StockBudgetReturnProtocol.Manifest([]));
        Assert.Throws<ArgumentException>(() => StockBudgetReturnProtocol.Manifest([first, first]));
        Assert.Throws<ArgumentException>(() => StockBudgetReturnProtocol.Manifest(Enumerable.Range(0, 5001).Select(_ => Guid.CreateVersion7())));
    }
    [Fact]
    public void ReturnProofBindsEveryReleaseDecisionAndCannotBeUsedAsAReadProof()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = SignProof(key, Proof());
        var publicKey = Convert.ToBase64String(key.ExportSubjectPublicKeyInfo());
        Assert.True(StockBudgetReturnProtocol.Verify(Tenant, request, publicKey));
        Assert.False(StockBudgetReturnProtocol.Verify(Guid.CreateVersion7(), request, publicKey));

        foreach (var changed in new[]
        {
            request with { ReturnId = Guid.CreateVersion7() }, request with { WindowId = Guid.CreateVersion7() },
            request with { DeviceId = Guid.CreateVersion7() }, request with { InstallationId = Guid.CreateVersion7() },
            request with { ManifestHash = new string('B', 64) }, request with { AllocationCount = 2 },
            request with { Challenge = "changed" }
        })
        {
            Assert.False(StockBudgetReturnProtocol.Verify(Tenant, changed, publicKey));
        }
        Assert.False(StockAuthorityProof.Verify(Tenant, new DownloadAllocationsRequest(request.DeviceId,
            request.InstallationId, 0, request.Challenge, request.Signature), publicKey));
    }
    [Fact]
    public void WrongKeyMalformedMaterialAndOtherCurvesDenyReturn()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var wrong = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var otherCurve = ECDsa.Create(ECCurve.NamedCurves.nistP384);
        var request = SignProof(key, Proof());
        Assert.False(StockBudgetReturnProtocol.Verify(Tenant, request, Convert.ToBase64String(wrong.ExportSubjectPublicKeyInfo())));
        Assert.False(StockBudgetReturnProtocol.Verify(Tenant, request, "invalid"));
        Assert.False(StockBudgetReturnProtocol.Verify(Tenant, request with
        {
            Signature = "invalid"
        }, Convert.ToBase64String(key.ExportSubjectPublicKeyInfo())));

        var unsupported = SignProof(otherCurve, Proof());
        Assert.False(StockBudgetReturnProtocol.Verify(Tenant, unsupported, Convert.ToBase64String(otherCurve.ExportSubjectPublicKeyInfo())));
    }
    [Fact]
    public void OnlyVerifiedBudgetOnlyPolicyCanEnterUnusedReturn()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var device = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var keys = new Dictionary<string, string> { ["return-fixture-key"] = Convert.ToBase64String(key.ExportSubjectPublicKeyInfo()) };
        var payload = Budget(device);
        var envelope = Sign(key, payload);
        Assert.Equal(payload, StockBudgetReturnProtocol.ReadBudget(envelope, keys));
        Assert.Null(StockBudgetReturnProtocol.ReadBudget(Sign(key, payload with
        {
            Purpose = "sale-authority"
        }), keys));

        Assert.Null(StockBudgetReturnProtocol.ReadBudget(Sign(key, payload with
        {
            PolicyVersion = "future-consumable-policy"
        }), keys));

        Assert.Null(StockBudgetReturnProtocol.ReadBudget(envelope with
        {
            Payload = Convert.ToBase64String("changed"u8.ToArray())
        }, keys));

        Assert.Null(StockBudgetReturnProtocol.ReadBudget(envelope, new Dictionary<string, string>()));
    }
    [Fact]
    public void ReturnedWindowRetainsDeadlineAndCannotBeReturnedAgainOrReopened()
    {
        var window = new StockAuthorityWindow(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(),
            Guid.CreateVersion7(), Guid.CreateVersion7(), "SHIFT", "{}", "actor", Start, 720);

        Assert.Throws<ArgumentException>(() => window.CloseAfterBudgetReturn(Guid.Empty, "actor", "Unused", Start));
        var id = Guid.CreateVersion7();
        window.CloseAfterBudgetReturn(id, "manager", "Confirmed unused", Start.AddHours(13));
        Assert.Equal(id, window.BudgetReturnId);
        Assert.Equal(Start.AddHours(12), window.ExpiresAt);
        Assert.False(window.IsOpenAt(Start.AddHours(1)));
        Assert.Throws<InvalidOperationException>(() => window.CloseAfterBudgetReturn(Guid.CreateVersion7(), "manager", "Retry", Start.AddHours(14)));
        window.CloseUnused("other", "Cannot replace closure", Start.AddHours(15));
        Assert.Equal("manager", window.ClosedBy);
        Assert.Equal(id, window.BudgetReturnId);
    }
    [Fact]
    public void RetainedReturnRequiresPositiveBoundedEvidence()
    {
        StockBudgetReturn Create(int count) => new(Guid.CreateVersion7(), Guid.CreateVersion7(),
            Guid.CreateVersion7(), Guid.CreateVersion7(), new string('A', 64), count, "{}", "manager",
            "Unused", Start, "key", "payload", "signature");
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(5001));
        var row = Create(2);
        Assert.Equal(2, row.AllocationCount);
        Assert.Equal("manager", row.CreatedBy);
    }
    [Fact]
    public async Task WriteUnusedReturnBrowserFixture()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var device = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var budget = Budget(device);
        var grant = Sign(key, budget);
        var manifest = StockBudgetReturnProtocol.Manifest([budget.GrantId]);
        var id = Guid.CreateVersion7();
        var receipt = Sign(key, new StockBudgetReturnReceiptPayload(1, "unused-stock-budget-return", id, budget.WindowId,
            Tenant, budget.BranchId, budget.DeviceId, budget.InstallationId, manifest, 1, Start.AddSeconds(10), "budget-only-return-v1"));

        var delivery = new AllocationDeliveryPayload(1, "stock-allocation-delivery", Tenant, budget.BranchId,
            budget.DeviceId, budget.InstallationId, StockAuthorityProof.RequestHash("synthetic-challenge"), Start, 0, false,
            [new AllocationDeliveryItem(grant, "Issued")]);

        var keys = new Dictionary<string, string> { ["return-fixture-key"] = Convert.ToBase64String(key.ExportSubjectPublicKeyInfo()) };
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "LlanPharm.slnx")))
        {
            directory = directory.Parent;
        }
        Assert.NotNull(directory);
        var output = Path.Combine(directory.FullName, "tmp", "verification", "budget-returns");
        Directory.CreateDirectory(output);
        await File.WriteAllTextAsync(Path.Combine(output, "browser-fixture.json"), JsonSerializer.Serialize(new
        {
            Scope = new
            {
                TenantId = Tenant,
                budget.BranchId,
                budget.DeviceId,
                budget.InstallationId
            },
            PublicKey = Convert.ToBase64String(device.ExportSubjectPublicKeyInfo()),
            DevicePrivateKey = Convert.ToBase64String(device.ExportPkcs8PrivateKey()),
            ServerMs = Start.ToUnixTimeMilliseconds(),
            ReturnId = id,
            budget.WindowId,
            ManifestHash = manifest,
            Response = new AllocationDeliveryResponse(keys, Sign(key, delivery)),
            ReturnReceipt = receipt,
            ReturnResponse = new AllocationDeliveryResponse(keys, Sign(key, delivery with
            {
                ServerUtc = Start.AddSeconds(10),
                Items = [new AllocationDeliveryItem(grant, "Returned", receipt)]
            }))
        }, JsonSerializerOptions.Web));
    }
}
