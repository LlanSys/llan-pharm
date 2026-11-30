using LP.Infrastructure.Features.Operations.StockAuthority;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LP.Application.Features.Operations.StockAuthority;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.Tests.Integration.TestFixtures;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace LP.Tests.Integration.Features.Operations;

public sealed partial class StockFoundationTests
{
    private const string DeliveryRoot = "/api/v1/operations/stock-allocations/";
    private static readonly JsonSerializerOptions AuthorityJson = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task AllocationWindowsRequirePermissionMfaAndRetainFixedWorkingShift()
    {
        using var data = await Prepare();
        using var device = await RegisterDevice(data, "Till A");
        var request = new OpenAuthorityWindowRequest(Guid.CreateVersion7(), device.Id, "SHIFT", 720);
        using var anonymous = factory.CreateClient();
        using var viewer = Client(data.Tenant, "viewer", "stock.view");
        using var noMfa = Client(data.Tenant, "no-mfa", Permissions, false);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Root + "authority/windows")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsJsonAsync(Root + "authority/windows", request)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await noMfa.PostAsJsonAsync(Root + "authority/windows", request)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await data.Creator.PostAsJsonAsync(Root + "authority/windows", request with
        {
            DurationMinutes = 721
        })).StatusCode);

        var id = await Post(data.Creator, "authority/windows", request);
        Assert.Equal(id, await Post(data.Creator, "authority/windows", request));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + "authority/windows", request with
        {
            DurationMinutes = 60
        })).StatusCode);

        var window = Assert.Single((await Read<AuthorityWindowResponse>(data.Creator, "authority/windows")).Items);
        Assert.Equal(TimeSpan.FromHours(12), window.ExpiresAt - window.StartsAt);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsync($"/api/v1/operations/branches/{data.BranchId}/deactivate", null)).StatusCode);
        await Post(data.Creator, $"authority/windows/{id}/close-unused", new AuthorityReasonRequest("No stock issued"));
        await Post(data.Creator, "authority/windows", request with
        {
            OperationId = Guid.CreateVersion7(),
            Reference = "SHIFT-2"
        });

        var foreignTenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(foreignTenant);
        using var foreign = Client(foreignTenant, "foreign");
        Assert.Empty((await Read<AuthorityWindowResponse>(foreign, "authority/windows")).Items);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.PostAsJsonAsync(Root + "authority/allocations",
            new IssueStockAllocationRequest(Guid.CreateVersion7(), id, data.LocationId, data.BatchId, 1, "FOREIGN"))).StatusCode);
    }

    [Fact]
    public async Task CompetingAllocationsCannotOversubscribeAndExactReplayDoesNotReserveTwice()
    {
        using var data = await Prepare();
        await Open(data, 100);
        using var device = await RegisterDevice(data, "Till A");
        var window = await Post(data.Creator, "authority/windows", new OpenAuthorityWindowRequest(Guid.CreateVersion7(), device.Id, "SHIFT", 720));
        var first = new IssueStockAllocationRequest(Guid.CreateVersion7(), window, data.LocationId, data.BatchId, 60, "A");
        var second = first with
        {
            OperationId = Guid.CreateVersion7(),
            Reference = "B"
        };

        var responses = await Task.WhenAll(data.Creator.PostAsJsonAsync(Root + "authority/allocations", first), data.Reviewer.PostAsJsonAsync(Root + "authority/allocations", second));

        try
        {
            Assert.Single(responses.Where(x => x.IsSuccessStatusCode));
            Assert.Single(responses.Where(x => x.StatusCode == HttpStatusCode.UnprocessableEntity));
            var winner = responses[0].IsSuccessStatusCode ? first : second;
            Assert.Equal(winner.OperationId, await Post(data.Creator, "authority/allocations", winner));
            Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + "authority/allocations", winner with
            {
                Quantity = 1
            })).StatusCode);

            var position = Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items);
            Assert.Equal(100, position.Quantity);
            Assert.Equal(60, position.HeldQuantity);
            Assert.Equal(40, position.UnallocatedQuantity);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + "documents",
                Document(data.LocationId, data.BatchId, "Receipt", "COLLISION", 1) with
                {
                    OperationId = winner.OperationId
                })).StatusCode);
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
    public async Task RevokedAllocationsStayHeldAcrossTransferIssueCountPostingAndWindowClosure()
    {
        using var data = await Prepare();
        await Open(data, 100);
        using var device = await RegisterDevice(data, "Till A");
        var window = await Post(data.Creator, "authority/windows", new OpenAuthorityWindowRequest(Guid.CreateVersion7(), device.Id, "SHIFT", 720));
        var grant = await Post(data.Creator, "authority/allocations", new IssueStockAllocationRequest(Guid.CreateVersion7(), window, data.LocationId, data.BatchId, 60, "BUDGET"));
        await Post(data.Creator, $"authority/allocations/{grant}/revoke", new AuthorityReasonRequest("Stop future use"));
        var count = await Post(data.Creator, "documents", Document(data.LocationId, data.BatchId, "Adjustment", "COUNT", 99));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Reviewer.PostAsJsonAsync(Root + $"documents/{count}/post", new ApprovalRequest("Reviewed count"))).StatusCode);
        var transfer = await Post(data.Creator, "transfers", new CreateStockTransferRequest(Guid.CreateVersion7(), data.LocationId, data.DestinationId, "TOO-MUCH", [new(data.BatchId, 41)]));
        await Post(data.Reviewer, $"transfers/{transfer}/approve", new ApprovalRequest("Reviewed custody"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsync(Root + $"transfers/{transfer}/issue", null)).StatusCode);
        var allowed = await Post(data.Creator, "transfers", new CreateStockTransferRequest(Guid.CreateVersion7(), data.LocationId, data.DestinationId, "UNALLOCATED", [new(data.BatchId, 40)]));
        await Post(data.Reviewer, $"transfers/{allowed}/approve", new ApprovalRequest("Reviewed custody"));
        await Post(data.Creator, $"transfers/{allowed}/issue", null);
        var position = Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items.Where(x => x.LocationId == data.LocationId));
        Assert.Equal(60, position.Quantity);
        Assert.Equal(60, position.HeldQuantity);
        Assert.Equal(0, position.UnallocatedQuantity);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + $"authority/windows/{window}/close-unused", new AuthorityReasonRequest("Cannot release unknown consumption"))).StatusCode);
        var delivery = await Download(device, data.Tenant);
        Assert.Equal("RevokedHeld", Assert.Single(delivery.Items).State);
    }

    [Fact]
    public async Task DeviceDeliveryRejectsWrongScopeKeyAndRevocationAndRetainsSignedBudget()
    {
        using var data = await Prepare();
        await Open(data, 100);
        using var device = await RegisterDevice(data, "Till A");
        using var other = await RegisterDevice(data, "Till B");
        var window = await Post(data.Creator, "authority/windows", new OpenAuthorityWindowRequest(Guid.CreateVersion7(), device.Id, "SHIFT", 720));
        await Post(data.Creator, "authority/allocations", new IssueStockAllocationRequest(Guid.CreateVersion7(), window, data.LocationId, data.BatchId, 40, "A"));
        var payload = await Download(device, data.Tenant);
        var item = Assert.Single(payload.Items);
        Assert.Equal("Issued", item.State);
        Assert.Equal(40, JsonSerializer.Deserialize<StockAllocationPayload>(Convert.FromBase64String(item.Grant.Payload), AuthorityJson)!.Quantity);
        Assert.Empty((await Download(other, data.Tenant)).Items);
        using var noSelector = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await noSelector.PostAsJsonAsync(DeliveryRoot + "challenge", new AllocationChallengeRequest(device.Id, device.Installation))).StatusCode);
        var request = await DeliveryProof(device, data.Tenant);
        var wrong = SignDownload(data.Tenant, request, other.Key);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await device.Client.PostAsJsonAsync(DeliveryRoot + "download", wrong)).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await device.Client.PostAsJsonAsync(DeliveryRoot + "download", request with
        {
            Page = 1
        })).StatusCode);

        var foreignTenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(foreignTenant);
        using var foreign = factory.CreateClient();
        foreign.DefaultRequestHeaders.Add("X-Tenant-Id", foreignTenant.ToString());
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await foreign.PostAsJsonAsync(DeliveryRoot + "download", request)).StatusCode);
        await Post(data.Creator, $"batches/{data.BatchId}/restriction", new BatchRestrictionRequest(Guid.CreateVersion7(), true, "Review batch"));
        Assert.Equal("RestrictedHeld", Assert.Single((await Download(device, data.Tenant)).Items).State);
        await SendAuthority<bool>(data.Creator, $"/api/v1/operations/tills/{device.Id}/revoke", new RevokeTillRequest("Retire installation"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await device.Client.PostAsJsonAsync(DeliveryRoot + "download", await DeliveryProof(device, data.Tenant))).StatusCode);
    }

    [Fact]
    public async Task ShiftExpiryAndChallengeExpiryDoNotReleaseOrExtendAuthority()
    {
        using var data = await Prepare();
        await Open(data, 100);
        var clock = new AuthorityClock(TimeProvider.System.GetUtcNow());
        using var server = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(clock)));
        using var manager = AuthorityManager(server, data.Tenant);
        using var device = await RegisterDevice(data, "Till A", server);
        var window = await Post(manager, "authority/windows", new OpenAuthorityWindowRequest(Guid.CreateVersion7(), device.Id, "SHIFT", 720));
        await Post(manager, "authority/allocations", new IssueStockAllocationRequest(Guid.CreateVersion7(), window, data.LocationId, data.BatchId, 40, "A"));
        var old = await DeliveryProof(device, data.Tenant);
        clock.Advance(TimeSpan.FromHours(12));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await device.Client.PostAsJsonAsync(DeliveryRoot + "download", old)).StatusCode);
        Assert.Equal("ExpiredHeld", Assert.Single((await Download(device, data.Tenant)).Items).State);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await manager.PostAsJsonAsync(Root + "authority/allocations", new IssueStockAllocationRequest(Guid.CreateVersion7(), window, data.LocationId, data.BatchId, 1, "LATE"))).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await manager.PostAsJsonAsync(Root + "authority/windows", new OpenAuthorityWindowRequest(Guid.CreateVersion7(), device.Id, "SLIDING", 720))).StatusCode);
        Assert.Equal(40, Assert.Single((await Read<BalanceResponse>(manager, "balances")).Items).HeldQuantity);
    }

    [Fact]
    public async Task AllocationRejectsWrongStorageAndBatchesThatExpireDuringShift()
    {
        using var data = await Prepare();
        await Open(data, 100);
        using var device = await RegisterDevice(data, "Till A");
        var clock = new AuthorityClock(new DateTimeOffset(Future(1).ToDateTime(new TimeOnly(20, 0)), TimeSpan.Zero));
        using var server = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(clock)));
        using var manager = AuthorityManager(server, data.Tenant);
        var window = await Post(manager, "authority/windows", new OpenAuthorityWindowRequest(Guid.CreateVersion7(), device.Id, "SHIFT", 720));
        var request = new IssueStockAllocationRequest(Guid.CreateVersion7(), window, data.DestinationId, data.BatchId, 1, "WRONG-STORAGE");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await manager.PostAsJsonAsync(Root + "authority/allocations", request)).StatusCode);
        var expiry = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), TimeZoneInfo.FindSystemTimeZoneById("Africa/Nairobi")).DateTime).AddDays(1);
        var batch = await Post(manager, "batches", new CreateBatchRequest(data.OwnerId, data.ProductId, "EXPIRES-DURING-SHIFT", expiry));
        var receipt = await Post(data.Creator, "documents", Document(data.LocationId, batch, "Receipt", "SHORT-LIFE", 10));
        await Post(data.Reviewer, $"documents/{receipt}/post", new ApprovalRequest("Reviewed receipt"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await manager.PostAsJsonAsync(Root + "authority/allocations", request with
        {
            LocationId = data.LocationId,
            BatchId = batch
        })).StatusCode);
    }

    [Fact]
    public async Task AllocationDeliveryAndManagementPagesRemainBounded()
    {
        using var data = await Prepare();
        await Open(data, 100);
        using var device = await RegisterDevice(data, "Till A");
        var window = await Post(data.Creator, "authority/windows", new OpenAuthorityWindowRequest(Guid.CreateVersion7(), device.Id, "SHIFT", 720));

        for (var index = 0; index < 51; index++)
        {
            await Post(data.Creator, "authority/allocations", new IssueStockAllocationRequest(Guid.CreateVersion7(), window, data.LocationId, data.BatchId, 1, "PAGE-" + index));
        }
        var first = await Download(device, data.Tenant);
        var second = await Download(device, data.Tenant, 1);
        Assert.Equal(50, first.Items.Count);
        Assert.True(first.HasMore);
        Assert.Single(second.Items);
        Assert.False(second.HasMore);
        Assert.Empty(first.Items.Select(x => x.Grant.Payload).Intersect(second.Items.Select(x => x.Grant.Payload)));
        var management = await Read<StockAllocationResponse>(data.Creator, "authority/allocations");
        Assert.Equal(50, management.Items.Count);
        Assert.True(management.HasMore);
        Assert.Single((await Read<StockAllocationResponse>(data.Creator, "authority/allocations?page=1")).Items);
        Assert.Equal(HttpStatusCode.BadRequest, (await data.Creator.GetAsync(Root + "authority/tills?page=-1")).StatusCode);
    }

    [Fact]
    public async Task DisabledSigningRejectsIssuanceWithoutChangingStock()
    {
        using var data = await Prepare();
        await Open(data, 100);
        using var device = await RegisterDevice(data, "Till A");
        using var server = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.PostConfigure<StockAuthoritySettings>(settings => settings.Enabled = false)));

        using var manager = AuthorityManager(server, data.Tenant);
        var window = await Post(manager, "authority/windows", new OpenAuthorityWindowRequest(Guid.CreateVersion7(), device.Id, "SHIFT", 720));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await manager.PostAsJsonAsync(Root + "authority/allocations",
            new IssueStockAllocationRequest(Guid.CreateVersion7(), window, data.LocationId, data.BatchId, 1, "DISABLED"))).StatusCode);

        Assert.Equal(0, Assert.Single((await Read<BalanceResponse>(manager, "balances")).Items).HeldQuantity);
    }

    [Fact]
    public async Task DeviceChallengeEnforcesConfiguredRateLimit()
    {
        using var data = await Prepare();
        using var server = factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RateLimiting:Enabled"] = "true",
                ["RateLimiting:AuthPolicy:PermitLimit"] = "1",
                ["RateLimiting:AuthPolicy:WindowSeconds"] = "60",
                ["RateLimiting:AuthPolicy:QueueLimit"] = "0"
            })));

        using var client = server.CreateClient();
        client.DefaultRequestHeaders.Add("X-Tenant-Id", data.Tenant.ToString());
        var request = new AllocationChallengeRequest(Guid.CreateVersion7(), Guid.CreateVersion7());
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync(DeliveryRoot + "challenge", request)).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.PostAsJsonAsync(DeliveryRoot + "challenge", request)).StatusCode);
    }

    private async Task<AuthorityDevice> RegisterDevice(Data data, string name, WebApplicationFactory<Program>? server = null)
    {
        var invitation = await SendAuthority<EnrollmentInvitationResponse>(data.Creator, "/api/v1/operations/enrollments", new IssueEnrollmentRequest(data.BranchId, name));
        AuthorityDevice? device = null;

        try
        {
            device = new AuthorityDevice(invitation.DeviceId, Guid.CreateVersion7(), (server ?? factory).CreateClient());
            device.Client.DefaultRequestHeaders.Add("X-Tenant-Id", data.Tenant.ToString());
            var message = $"llanpharm-enrollment-v1\n{data.Tenant:D}\n{invitation.DeviceId:D}\n{device.Installation:D}\n{invitation.Token}";
            var request = new RedeemEnrollmentRequest(invitation.DeviceId, device.Installation, invitation.Token,
                Convert.ToBase64String(device.Key.ExportSubjectPublicKeyInfo()),
                Convert.ToBase64String(device.Key.SignData(Encoding.UTF8.GetBytes(message), HashAlgorithmName.SHA256,
                    DSASignatureFormat.IeeeP1363FixedFieldConcatenation)));

            await SendAuthority<EnrollmentReceipt>(device.Client, "/api/v1/operations/pairing", request);
            var registered = device;
            device = null;
            return registered;
        }
        finally
        {
            device?.Dispose();
        }
    }

    private static HttpClient AuthorityManager(WebApplicationFactory<Program> server, Guid tenant)
    {
        var client = server.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TestAuthHandler.AuthenticationScheme);
        client.DefaultRequestHeaders.Add("X-Test-TenantId", tenant.ToString());
        client.DefaultRequestHeaders.Add("X-Test-UserId", "stock-creator");
        client.DefaultRequestHeaders.Add("X-Test-Permissions", Permissions);
        client.DefaultRequestHeaders.Add("X-Test-Mfa", "true");
        return client;
    }
    private static async Task<T> SendAuthority<T>(HttpClient client, string route, object request)
    {
        using var response = await client.PostAsJsonAsync(route, request);
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        var result = await response.Content.ReadFromJsonAsync<AppResponse<T>>();
        Assert.True(result!.IsSuccess);
        return result.Data!;
    }
    private static async Task<DownloadAllocationsRequest> DeliveryProof(AuthorityDevice device, Guid tenant, int page = 0)
    {
        var challenge = await SendAuthority<AllocationChallengeResponse>(device.Client, DeliveryRoot + "challenge", new AllocationChallengeRequest(device.Id, device.Installation, page));
        return SignDownload(tenant, new DownloadAllocationsRequest(device.Id, device.Installation, page, challenge.Challenge, ""), device.Key);
    }
    private static DownloadAllocationsRequest SignDownload(Guid tenant, DownloadAllocationsRequest request, ECDsa key)
    {
        var message = $"llanpharm-stock-read-v1\n{tenant:D}\n{request.DeviceId:D}\n{request.InstallationId:D}\n{request.Page}\n{request.Challenge}";
        return request with
        {
            Signature = Convert.ToBase64String(key.SignData(Encoding.UTF8.GetBytes(message), HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation))
        };
    }
    private static async Task<AllocationDeliveryPayload> Download(AuthorityDevice device, Guid tenant, int page = 0)
    {
        var request = await DeliveryProof(device, tenant, page);
        var response = await SendAuthority<AllocationDeliveryResponse>(device.Client, DeliveryRoot + "download", request);
        using var key = ECDsa.Create();
        key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(response.VerificationKeys[response.Delivery.KeyId]), out _);
        Assert.True(key.VerifyData(Convert.FromBase64String(response.Delivery.Payload), Convert.FromBase64String(response.Delivery.Signature), HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation));
        var payload = JsonSerializer.Deserialize<AllocationDeliveryPayload>(Convert.FromBase64String(response.Delivery.Payload), AuthorityJson)!;
        Assert.Equal(StockAuthorityProof.RequestHash(request.Challenge), payload.RequestHash);
        Assert.Equal(device.Installation, payload.InstallationId);
        Assert.Equal(tenant, payload.TenantId);

        foreach (var item in payload.Items)
        {
            using var grantKey = ECDsa.Create();
            grantKey.ImportSubjectPublicKeyInfo(Convert.FromBase64String(response.VerificationKeys[item.Grant.KeyId]), out _);
            Assert.True(grantKey.VerifyData(Convert.FromBase64String(item.Grant.Payload), Convert.FromBase64String(item.Grant.Signature), HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation));
        }
        return payload;
    }
    private sealed class AuthorityClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
        {
            return now;
        }

        public void Advance(TimeSpan duration)
        {
            now += duration;
        }
    }
    private sealed record AuthorityDevice(Guid Id, Guid Installation, HttpClient Client) : IDisposable
    {
        public ECDsa Key { get; } = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        public void Dispose()
        {
            Key.Dispose();
            Client.Dispose();
        }
    }
}
