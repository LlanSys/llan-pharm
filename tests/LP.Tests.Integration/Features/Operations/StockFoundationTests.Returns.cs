using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LP.Application.Features.Operations.StockAuthority;
using LP.Application.Features.Operations.StockAuthority.Contracts;
using LP.Persistence.Features.Operations.DataContext;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace LP.Tests.Integration.Features.Operations;

public sealed partial class StockFoundationTests
{
    [Fact]
    public async Task UnusedReturnClosesTheWindowOnceWithoutAStockMovement()
    {
        using var data = await Prepare();
        await Open(data, 100);
        using var device = await RegisterDevice(data, "Return till");
        var (window, ids) = await BudgetWindow(data, device, 40, 10);
        var before = (await Read<MovementResponse>(data.Creator, "movements")).Items.Count;
        var proof = await ReturnProof(device, data.Tenant, window, ids);
        var request = new CompleteUnusedBudgetReturnRequest(proof, "Reviewed unused budgets at the frozen till");
        Assert.Equal(proof.ReturnId, await Post(data.Creator, "authority/unused-returns", request));
        Assert.Equal(proof.ReturnId, await Post(data.Reviewer, "authority/unused-returns", request));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + "authority/unused-returns", request with
        {
            Reason = "Changed audit"
        })).StatusCode);

        var position = Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items);
        Assert.Equal(100, position.Quantity);
        Assert.Equal(100, position.LedgerQuantity);
        Assert.Equal(0, position.HeldQuantity);
        Assert.Equal(100, position.UnallocatedQuantity);
        Assert.Equal(before, (await Read<MovementResponse>(data.Creator, "movements")).Items.Count);
        var returned = Assert.Single((await Read<StockBudgetReturnResponse>(data.Creator, "authority/unused-returns")).Items);
        Assert.Equal(2, returned.AllocationCount);
        Assert.Equal("stock-creator", returned.CompletedBy);
        var closed = Assert.Single((await Read<AuthorityWindowResponse>(data.Creator, "authority/windows")).Items);
        Assert.NotNull(closed.ClosedAt);
        var delivery = await Download(device, data.Tenant);
        Assert.All(delivery.Items, item => Assert.Equal("Returned", item.State));
        Assert.NotNull(delivery.Items[0].ReturnReceipt);
        var receipt = ReadReturnReceipt(delivery.Items[0].ReturnReceipt!);
        Assert.Equal(proof.ReturnId, receipt.ReturnId);
        Assert.Equal(proof.ManifestHash, receipt.ManifestHash);
        Assert.Equal(2, receipt.AllocationCount);
        Assert.Equal(window, receipt.WindowId);
        var count = await Post(data.Creator, "documents", Document(data.LocationId, data.BatchId, "Adjustment", "AFTER-RETURN", 99));
        await Post(data.Reviewer, $"documents/{count}/post", new ApprovalRequest("Reviewed recount"));
        await Post(data.Creator, "authority/windows", new OpenAuthorityWindowRequest(Guid.CreateVersion7(), device.Id, "NEXT-SHIFT", 720));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + "documents",
            Document(data.LocationId, data.BatchId, "Receipt", "ID-COLLISION", 1) with
            {
                OperationId = proof.ReturnId
            })).StatusCode);
    }
    [Fact]
    public async Task ReturningOneTillCannotReleaseAnotherTillsStock()
    {
        using var data = await Prepare();
        await Open(data, 100);
        using var first = await RegisterDevice(data, "A");
        using var second = await RegisterDevice(data, "B");
        var (window, ids) = await BudgetWindow(data, first, 40);
        await BudgetWindow(data, second, 30);
        await Post(data.Creator, "authority/unused-returns", new CompleteUnusedBudgetReturnRequest(await ReturnProof(first, data.Tenant, window, ids), "Unused A"));
        var position = Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items);
        Assert.Equal(30, position.HeldQuantity);
        Assert.Equal(70, position.UnallocatedQuantity);
        Assert.Equal("Issued", Assert.Single((await Download(second, data.Tenant)).Items).State);
        var transfer = await Post(data.Creator, "transfers", new CreateStockTransferRequest(Guid.CreateVersion7(), data.LocationId,
            data.DestinationId, "RETURNED-STOCK", [new(data.BatchId, 70)]));

        await Post(data.Reviewer, $"transfers/{transfer}/approve", new ApprovalRequest("Reviewed custody"));
        await Post(data.Creator, $"transfers/{transfer}/issue", null);
        position = Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items, x => x.LocationId == data.LocationId);
        Assert.Equal(30, position.Quantity);
        Assert.Equal(30, position.HeldQuantity);
    }
    [Fact]
    public async Task ReturnRequiresManagerPermissionMfaAndTheCurrentDeviceProof()
    {
        using var data = await Prepare();
        await Open(data, 100);
        using var device = await RegisterDevice(data, "A");
        using var other = await RegisterDevice(data, "B");
        var (window, ids) = await BudgetWindow(data, device, 40);
        var proof = await ReturnProof(device, data.Tenant, window, ids);
        var request = new CompleteUnusedBudgetReturnRequest(proof, "Unused");
        using var viewer = Client(data.Tenant, "viewer", "stock.view");
        using var noMfa = Client(data.Tenant, "no-mfa", Permissions, false);
        Assert.Equal(HttpStatusCode.Unauthorized, (await device.Client.PostAsJsonAsync(Root + "authority/unused-returns", request)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsJsonAsync(Root + "authority/unused-returns", request)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await noMfa.PostAsJsonAsync(Root + "authority/unused-returns", request)).StatusCode);
        var wrong = proof with
        {
            Signature = Convert.ToBase64String(other.Key.SignData(Encoding.UTF8.GetBytes(
            StockBudgetReturnProtocol.Frame(data.Tenant, proof)), HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation))
        };

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + "authority/unused-returns", request with
        {
            Proof = wrong
        })).StatusCode);

        var foreignId = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(foreignId);
        using var foreign = Client(foreignId, "foreign");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.PostAsJsonAsync(Root + "authority/unused-returns", request)).StatusCode);
        Assert.Empty((await Read<StockBudgetReturnResponse>(foreign, "authority/unused-returns")).Items);
        await SendAuthority<bool>(data.Creator, $"/api/v1/operations/tills/{device.Id}/revoke", new RevokeTillRequest("Retire"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + "authority/unused-returns", request)).StatusCode);
        Assert.Equal(40, Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items).HeldQuantity);
    }
    [Fact]
    public async Task IncompleteAndChangedManifestsLeaveReservationsHeld()
    {
        using var data = await Prepare();
        await Open(data, 100);
        using var device = await RegisterDevice(data, "A");
        var (window, ids) = await BudgetWindow(data, device, 20, 10);
        var incomplete = await ReturnProof(device, data.Tenant, window, [ids[0]]);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + "authority/unused-returns", new CompleteUnusedBudgetReturnRequest(incomplete, "Incomplete"))).StatusCode);
        var earlier = await ReturnProof(device, data.Tenant, window, ids);
        var later = await Post(data.Creator, "authority/allocations", new IssueStockAllocationRequest(Guid.CreateVersion7(), window, data.LocationId, data.BatchId, 5, "AFTER-FREEZE"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + "authority/unused-returns", new CompleteUnusedBudgetReturnRequest(earlier, "Snapshot changed"))).StatusCode);
        Assert.Equal(35, Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items).HeldQuantity);
        await Post(data.Creator, "authority/unused-returns", new CompleteUnusedBudgetReturnRequest(await ReturnProof(device, data.Tenant, window, [.. ids, later]), "Refreshed frozen manifest"));
        Assert.Equal(0, Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items).HeldQuantity);
    }
    [Fact]
    public async Task IssuanceAndUnusedReturnSerializeWithoutLosingAnyHeldQuantity()
    {
        using var data = await Prepare();
        await Open(data, 100);
        using var device = await RegisterDevice(data, "A");
        var (window, ids) = await BudgetWindow(data, device, 40);
        var proof = await ReturnProof(device, data.Tenant, window, ids);
        var responses = await Task.WhenAll(data.Creator.PostAsJsonAsync(Root + "authority/unused-returns", new CompleteUnusedBudgetReturnRequest(proof, "Unused")),
            data.Reviewer.PostAsJsonAsync(Root + "authority/allocations", new IssueStockAllocationRequest(Guid.CreateVersion7(), window, data.LocationId, data.BatchId, 10, "RACE")));

        try
        {
            Assert.Single(responses, x => x.IsSuccessStatusCode);
            Assert.Single(responses, x => x.StatusCode == HttpStatusCode.UnprocessableEntity);
            var position = Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items);
            Assert.Equal(100, position.Quantity);
            Assert.Equal(responses[0].IsSuccessStatusCode ? 0 : 50, position.HeldQuantity);
        }
        finally
        {
            foreach (var response in responses)
            {
                response.Dispose();
            }
        }
    }
    [Fact]
    public async Task ConcurrentReturnsHaveOneDurableClosureAndStableReplay()
    {
        using var data = await Prepare();
        await Open(data, 100);
        using var device = await RegisterDevice(data, "A");
        var (window, ids) = await BudgetWindow(data, device, 40);
        var first = await ReturnProof(device, data.Tenant, window, ids);
        var second = await ReturnProof(device, data.Tenant, window, ids);
        var responses = await Task.WhenAll(data.Creator.PostAsJsonAsync(Root + "authority/unused-returns", new CompleteUnusedBudgetReturnRequest(first, "Unused")),
            data.Reviewer.PostAsJsonAsync(Root + "authority/unused-returns", new CompleteUnusedBudgetReturnRequest(second, "Unused")));

        try
        {
            Assert.Single(responses, x => x.IsSuccessStatusCode);
            Assert.Single(responses, x => x.StatusCode == HttpStatusCode.UnprocessableEntity);
            Assert.Single((await Read<StockBudgetReturnResponse>(data.Creator, "authority/unused-returns")).Items);
            var winner = responses[0].IsSuccessStatusCode ? first : second;
            Assert.Equal(winner.ReturnId, await Post(data.Creator, "authority/unused-returns", new CompleteUnusedBudgetReturnRequest(winner with
            {
                Challenge = "expired",
                Signature = "unavailable"
            }, "Unused")));

            Assert.Equal(0, Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items).HeldQuantity);
        }
        finally
        {
            foreach (var response in responses)
            {
                response.Dispose();
            }
        }
    }
    [Fact]
    public async Task ExpiryDoesNotReleaseButFreshProofCanReturnAnExpiredRevokedBudget()
    {
        using var data = await Prepare();
        await Open(data, 100);
        var clock = new AuthorityClock(TimeProvider.System.GetUtcNow());
        using var server = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(clock)));
        using var manager = AuthorityManager(server, data.Tenant);
        using var device = await RegisterDevice(data, "A", server);
        var window = await Post(manager, "authority/windows", new OpenAuthorityWindowRequest(Guid.CreateVersion7(), device.Id, "SHIFT", 720));
        var grant = await Post(manager, "authority/allocations", new IssueStockAllocationRequest(Guid.CreateVersion7(), window, data.LocationId, data.BatchId, 40, "A"));
        var old = await ReturnProof(device, data.Tenant, window, [grant]);
        await Post(manager, $"authority/allocations/{grant}/revoke", new AuthorityReasonRequest("Stop future use"));
        clock.Advance(TimeSpan.FromHours(12));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await manager.PostAsJsonAsync(Root + "authority/unused-returns", new CompleteUnusedBudgetReturnRequest(old, "Expired proof"))).StatusCode);
        Assert.Equal(40, Assert.Single((await Read<BalanceResponse>(manager, "balances")).Items).HeldQuantity);
        await Post(manager, "authority/unused-returns", new CompleteUnusedBudgetReturnRequest(await ReturnProof(device, data.Tenant, window, [grant]), "Reviewed unused after expiry"));
        Assert.Equal(0, Assert.Single((await Read<BalanceResponse>(manager, "balances")).Items).HeldQuantity);
    }
    [Fact]
    public async Task FutureConsumablePoliciesAndLedgerMismatchCannotUseZeroUseReturn()
    {
        using var data = await Prepare();
        await Open(data, 100);
        using var device = await RegisterDevice(data, "A");
        var (window, ids) = await BudgetWindow(data, device, 40);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OperationsDBContext>();
        var row = await db.StockAllocations.IgnoreQueryFilters().SingleAsync(x => x.TenantId == data.Tenant && x.Id == ids[0]);
        var original = JsonSerializer.Deserialize<StockAllocationPayload>(Convert.FromBase64String(row.Payload), AuthorityJson)!;
        var signed = factory.Services.GetRequiredService<IStockAuthorityCryptography>().Sign(original with
        {
            Purpose = "sale-authority"
        });

        await db.StockAllocations.IgnoreQueryFilters().Where(x => x.TenantId == data.Tenant && x.Id == row.Id)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.Payload, signed.Payload).SetProperty(x => x.Signature, signed.Signature));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + "authority/unused-returns",
            new CompleteUnusedBudgetReturnRequest(await ReturnProof(device, data.Tenant, window, ids), "Wrong policy"))).StatusCode);

        await db.StockAllocations.IgnoreQueryFilters().Where(x => x.TenantId == data.Tenant && x.Id == row.Id)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.Payload, row.Payload).SetProperty(x => x.Signature, row.Signature));

        await db.StockBalances.IgnoreQueryFilters().Where(x => x.TenantId == data.Tenant && x.LocationId == data.LocationId && x.BatchId == data.BatchId)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.Quantity, 101));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + "authority/unused-returns",
            new CompleteUnusedBudgetReturnRequest(await ReturnProof(device, data.Tenant, window, ids), "Mismatch"))).StatusCode);

        Assert.Empty((await Read<StockBudgetReturnResponse>(data.Creator, "authority/unused-returns")).Items);
    }
    [Fact]
    public async Task ReturnMarkerCannotReferenceAnotherWindowAndReadScopeCannotBeChanged()
    {
        using var data = await Prepare();
        await Open(data, 100);
        using var first = await RegisterDevice(data, "A");
        using var second = await RegisterDevice(data, "B");
        var (window, ids) = await BudgetWindow(data, first, 40);
        var proof = await ReturnProof(first, data.Tenant, window, ids);
        await Post(data.Creator, "authority/unused-returns", new CompleteUnusedBudgetReturnRequest(proof, "Unused"));
        var otherWindow = await Post(data.Creator, "authority/windows", new OpenAuthorityWindowRequest(Guid.CreateVersion7(), second.Id, "OTHER", 720));
        await Post(data.Creator, $"authority/windows/{otherWindow}/close-unused", new AuthorityReasonRequest("Empty"));
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OperationsDBContext>();
        var error = await Assert.ThrowsAsync<PostgresException>(() => db.AuthorityWindows.IgnoreQueryFilters()
            .Where(x => x.TenantId == data.Tenant && x.Id == otherWindow).ExecuteUpdateAsync(set => set.SetProperty(x => x.BudgetReturnId, (Guid?)proof.ReturnId)));

        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, error.SqlState);
        var challenge = await SendAuthority<AllocationChallengeResponse>(first.Client, DeliveryRoot + "challenge", new AllocationChallengeRequest(first.Id, first.Installation, 0, window));
        var read = SignDownload(data.Tenant, new DownloadAllocationsRequest(first.Id, first.Installation, 0, challenge.Challenge, "", otherWindow), first.Key);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await first.Client.PostAsJsonAsync(DeliveryRoot + "download", read)).StatusCode);
    }
    private async Task<(Guid Window, Guid[] Allocations)> BudgetWindow(Data data, AuthorityDevice device, params long[] quantities)
    {
        var window = await Post(data.Creator, "authority/windows", new OpenAuthorityWindowRequest(Guid.CreateVersion7(), device.Id, "SHIFT-" + device.Id.ToString("N"), 720));
        var ids = new List<Guid>();

        foreach (var quantity in quantities)
        {
            ids.Add(await Post(data.Creator, "authority/allocations", new IssueStockAllocationRequest(Guid.CreateVersion7(), window,
                data.LocationId, data.BatchId, quantity, "A-" + ids.Count)));
        }
        return (window, ids.ToArray());
    }
    private static async Task<UnusedBudgetReturnProof> ReturnProof(AuthorityDevice device, Guid tenant, Guid window, Guid[] ids)
    {
        var challenge = await SendAuthority<AllocationChallengeResponse>(device.Client, DeliveryRoot + "challenge", new AllocationChallengeRequest(device.Id, device.Installation, 0, window));
        var proof = new UnusedBudgetReturnProof(Guid.CreateVersion7(), window, device.Id, device.Installation,
            StockBudgetReturnProtocol.Manifest(ids), ids.Length, challenge.Challenge, "");

        return proof with
        {
            Signature = Convert.ToBase64String(device.Key.SignData(Encoding.UTF8.GetBytes(StockBudgetReturnProtocol.Frame(tenant, proof)),
            HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation))
        };
    }
    private StockBudgetReturnReceiptPayload ReadReturnReceipt(StockSignedEnvelope envelope)
    {
        using var key = ECDsa.Create();
        key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(factory.Services.GetRequiredService<IStockAuthorityCryptography>().VerificationKeys[envelope.KeyId]), out _);
        Assert.True(key.VerifyData(Convert.FromBase64String(envelope.Payload), Convert.FromBase64String(envelope.Signature), HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation));
        return JsonSerializer.Deserialize<StockBudgetReturnReceiptPayload>(Convert.FromBase64String(envelope.Payload), AuthorityJson)!;
    }
}
