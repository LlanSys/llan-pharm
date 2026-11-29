using LP.Api.Extensions;
using LP.Api.Configuration;
using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using LP.Domain.Features.Operations.Branches.Entities;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using LP.Application.Features.Operations.Enrollment;
using LP.Domain.Shared.Contracts.Common;
using LP.Persistence.Features.Operations.DataContext;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
using LP.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LP.Tests.Integration.Features.Operations;

[Collection("Starter API")]
public sealed class OperationsTenantIsolationTests(LlanPharmWebApplicationFactory factory)
{
    private const string Root = "/api/v1/operations";
    private const string Manage = "branches.view,branches.manage,tills.manage";

    [Fact]
    public async Task PermissionsAndTenantOwnershipProtectBranchesAndDevices()
    {
        var tenant = Guid.CreateVersion7();
        var foreignTenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant);
        await factory.RegisterTenantAsync(foreignTenant);
        using var owner = Client(tenant, Manage);
        using var foreign = Client(foreignTenant, Manage);
        using var denied = Client(tenant, "");
        using var withoutMfa = Client(tenant, Manage, false);
        Assert.Equal(HttpStatusCode.Forbidden, (await withoutMfa.GetAsync(Root + "/branches")).StatusCode);
        using var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Root + "/branches")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await denied.PostAsJsonAsync(Root + "/branches", new CreateBranchRequest("A", "Branch A"))).StatusCode);
        var branch = await Post<BranchResponse>(owner, "/branches", new CreateBranchRequest("A", "Branch A"));
        Assert.Empty((await Get<IReadOnlyList<BranchResponse>>(foreign, "/branches"))!);
        Assert.Equal(HttpStatusCode.NotFound, (await foreign.PostAsJsonAsync(Root + "/enrollments", new IssueEnrollmentRequest(branch.Id, "Foreign"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await foreign.PostAsync(Root + $"/branches/{branch.Id}/deactivate", null)).StatusCode);
        // Branch codes are normalized within each chain, not globally.
        await Post<BranchResponse>(foreign, "/branches", new CreateBranchRequest("a", "Other chain"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await owner.PostAsJsonAsync(Root + "/branches", new CreateBranchRequest("a", "Duplicate"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync(Root + "/branches", new CreateBranchRequest("bad code", "Invalid"))).StatusCode);
        var invitation = await Post<EnrollmentInvitationResponse>(owner, "/enrollments", new IssueEnrollmentRequest(branch.Id, "Till A"));
        Assert.Equal(HttpStatusCode.NotFound, (await foreign.PostAsJsonAsync(Root + $"/tills/{invitation.DeviceId}/revoke", new RevokeTillRequest("Wrong chain"))).StatusCode);
        Assert.DoesNotContain((await Get<IReadOnlyList<EnrollmentAuditResponse>>(foreign, "/enrollment-audit"))!, item => item.BranchId == branch.Id);
    }

    [Fact]
    public async Task PairingIsKeyBoundRetryableAuditedAndStoresNoPlaintextSecret()
    {
        var (tenant, owner, invitation) = await Prepare();

        using (owner)
        using (var key = ECDsa.Create(ECCurve.NamedCurves.nistP256))
        using (var wrongKey = ECDsa.Create(ECCurve.NamedCurves.nistP256))
        using (var device = PairingClient(tenant))
        {
            var request = Proof(tenant, invitation, key);
            var receipt = await Post<EnrollmentReceipt>(device, "/pairing", request);
            var retry = await Post<EnrollmentReceipt>(device, "/pairing", request);
            Assert.Equal(receipt, retry);
            Assert.Equal(invitation.BranchId, receipt.BranchId);
            Assert.Equal(request.InstallationId, receipt.InstallationId);
            var otherKey = Proof(tenant, invitation, wrongKey) with { InstallationId = request.InstallationId };
            otherKey = Sign(tenant, otherKey, wrongKey);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, (await device.PostAsJsonAsync(Root + "/pairing", otherKey)).StatusCode);
            var audit = await Get<IReadOnlyList<EnrollmentAuditResponse>>(owner, "/enrollment-audit");
            Assert.Single(audit!.Where(item => item.Action == "enrollment_completed"));
            Assert.Equal($"device:{invitation.DeviceId:D}", audit.Single(item => item.Action == "enrollment_completed").ActorId);
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OperationsDBContext>();
            var row = await db.Tills.IgnoreQueryFilters().SingleAsync(item => item.TenantId == tenant && item.Id == invitation.DeviceId);
            Assert.NotEqual(invitation.Token, row.TokenHash);
            Assert.Equal(EnrollmentProof.HashToken(invitation.Token), row.TokenHash);
            var listing = await owner.GetStringAsync(Root + $"/branches/{invitation.BranchId}/tills");
            Assert.DoesNotContain(invitation.Token, listing, StringComparison.Ordinal);
            Assert.DoesNotContain(request.PublicKey, listing, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task ConcurrentRedemptionHasOneInstallationAndOneCompletionEvent()
    {
        var (tenant, owner, invitation) = await Prepare();

        using (owner)
        using (var keyA = ECDsa.Create(ECCurve.NamedCurves.nistP256))
        using (var keyB = ECDsa.Create(ECCurve.NamedCurves.nistP256))
        using (var deviceA = PairingClient(tenant))
        using (var deviceB = PairingClient(tenant))
        {
            var responses = await Task.WhenAll(deviceA.PostAsJsonAsync(Root + "/pairing", Proof(tenant, invitation, keyA)),
                deviceB.PostAsJsonAsync(Root + "/pairing", Proof(tenant, invitation, keyB)));

            Assert.Single(responses.Where(item => item.StatusCode == HttpStatusCode.OK));
            Assert.Single(responses.Where(item => item.StatusCode == HttpStatusCode.UnprocessableEntity));
            Assert.Single((await Get<IReadOnlyList<EnrollmentAuditResponse>>(owner, "/enrollment-audit"))!.Where(item => item.Action == "enrollment_completed"));
        }
    }

    [Fact]
    public async Task InvalidProofExpiredSecretAndWrongWorkspaceCannotEnroll()
    {
        var (tenant, owner, invitation) = await Prepare();

        using (owner)
        using (var key = ECDsa.Create(ECCurve.NamedCurves.nistP256))
        using (var device = PairingClient(tenant))
        {
            var request = Proof(tenant, invitation, key);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, (await device.PostAsJsonAsync(Root + "/pairing", request with { Signature = Convert.ToBase64String(new byte[64]) })).StatusCode);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, (await device.PostAsJsonAsync(Root + "/pairing", Sign(tenant, request with { Token = new string('0', 64) }, key))).StatusCode);
            var foreign = Guid.CreateVersion7();
            await factory.RegisterTenantAsync(foreign);
            using var wrongTenant = PairingClient(foreign);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, (await wrongTenant.PostAsJsonAsync(Root + "/pairing", Proof(foreign, invitation, key))).StatusCode);
            using var noSelector = factory.CreateClient();
            Assert.Equal(HttpStatusCode.BadRequest, (await noSelector.PostAsJsonAsync(Root + "/pairing", request)).StatusCode);
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OperationsDBContext>();
            await db.Tills.IgnoreQueryFilters().Where(item => item.TenantId == tenant && item.Id == invitation.DeviceId)
                .ExecuteUpdateAsync(update => update.SetProperty(item => item.ExpiresAt, DateTimeOffset.UnixEpoch));

            Assert.Equal(HttpStatusCode.UnprocessableEntity, (await device.PostAsJsonAsync(Root + "/pairing", request)).StatusCode);
        }
    }

    [Fact]
    public async Task RevocationIsTerminalAndDeactivatedBranchBlocksPairing()
    {
        var (tenant, owner, invitation) = await Prepare();

        using (owner)
        using (var key = ECDsa.Create(ECCurve.NamedCurves.nistP256))
        using (var device = PairingClient(tenant))
        {
            var request = Proof(tenant, invitation, key);
            await Post<EnrollmentReceipt>(device, "/pairing", request);
            await Post<bool>(owner, $"/tills/{invitation.DeviceId}/revoke", new RevokeTillRequest("Lost device"));
            await Post<bool>(owner, $"/tills/{invitation.DeviceId}/revoke", new RevokeTillRequest("Retry"));
            Assert.Equal(HttpStatusCode.UnprocessableEntity, (await device.PostAsJsonAsync(Root + "/pairing", request)).StatusCode);
            var second = await Post<EnrollmentInvitationResponse>(owner, "/enrollments", new IssueEnrollmentRequest(invitation.BranchId, "Till B"));
            await Post<bool>(owner, $"/branches/{invitation.BranchId}/deactivate", null);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, (await device.PostAsJsonAsync(Root + "/pairing", Proof(tenant, second, key))).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await owner.PostAsJsonAsync(Root + "/enrollments", new IssueEnrollmentRequest(invitation.BranchId, "Till C"))).StatusCode);
            Assert.Single((await Get<IReadOnlyList<EnrollmentAuditResponse>>(owner, "/enrollment-audit"))!.Where(item => item.Action == "till_revoked"));
        }
    }

    [Fact]
    public async Task OneInstallationCannotBindAnotherDeviceAndTenantWritesAreFenced()
    {
        var (tenant, owner, invitation) = await Prepare();

        using (owner)
        using (var key = ECDsa.Create(ECCurve.NamedCurves.nistP256))
        using (var device = PairingClient(tenant))
        {
            var first = Proof(tenant, invitation, key);
            await Post<EnrollmentReceipt>(device, "/pairing", first);
            var second = await Post<EnrollmentInvitationResponse>(owner, "/enrollments", new IssueEnrollmentRequest(invitation.BranchId, "Other till"));
            var reused = Sign(tenant, Proof(tenant, second, key) with { InstallationId = first.InstallationId }, key);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, (await device.PostAsJsonAsync(Root + "/pairing", reused)).StatusCode);
            using var scope = factory.Services.CreateScope();
            var options = scope.ServiceProvider.GetRequiredService<DbContextOptions<OperationsPostgreSqlDBContext>>();
            await using var db = new OperationsPostgreSqlDBContext(options, TimeProvider.System, new FixedTenant(tenant), new FixedActor());
            var branch = await db.Branches.SingleAsync(item => item.Id == invitation.BranchId);
            Assert.Equal(tenant, branch.TenantId);
            db.Branches.Add(new PharmacyBranch
            { TenantId = Guid.CreateVersion7(), Code = "FOREIGN", Name = "Should fail", CreatedBy = "actor" });

            await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
        }
    }

    [Fact]
    [Trait("Category", "BrowserAcceptance")]
    public async Task RealBrowserPairsThroughApiRecoversLostResponseAndReloadsOffline()
    {
        var (tenant, owner, invitation) = await Prepare();
        using var ownerClient = owner;
        var repository = new DirectoryInfo(AppContext.BaseDirectory);

        while (repository is not null && !File.Exists(Path.Combine(repository.FullName, "LlanPharm.slnx")))
        {
            repository = repository.Parent;
        }
        Assert.NotNull(repository);
        var root = repository.FullName;
        var published = Path.Combine(root, "artifacts", "till", "wwwroot");
        Assert.True(File.Exists(Path.Combine(published, "index.html")), "Publish LP.UI.Till before browser acceptance.");
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(server => server.Listen(IPAddress.Loopback, 0));
        await using var host = builder.Build();
        host.UseSecurityHeaders();
        host.UsePublishedTill(new TillHostingSettings { Enabled = true, PublishedPath = published });
        using var api = factory.CreateClient();
        host.MapPost(Root + "/pairing", async (HttpContext context) =>
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, Root + "/pairing");
            request.Headers.Add("X-Tenant-Id", context.Request.Headers["X-Tenant-Id"].ToString());
            request.Content = new StreamContent(context.Request.Body);
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
            using var response = await api.SendAsync(request, context.RequestAborted);
            context.Response.StatusCode = (int)response.StatusCode;
            context.Response.ContentType = "application/json";
            await response.Content.CopyToAsync(context.Response.Body, context.RequestAborted);
        });



        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        await host.StartAsync(timeout.Token);

        try
        {
            var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("LLANPHARM_NODE") ?? "node")
            {
                WorkingDirectory = root, UseShellExecute = false, RedirectStandardOutput = true,
                RedirectStandardError = true, CreateNoWindow = true
            };

            start.ArgumentList.Add(Path.Combine(root, "tests", "LP.Tests.Browser", "enrollment-acceptance.mjs"));
            start.Environment["LP_TEST_TILL_ORIGIN"] = host.Urls.Single();
            start.Environment["LP_TEST_PAIRING_CODE"] = $"{tenant:D}.{invitation.DeviceId:D}.{invitation.Token}";
            using var process = Process.Start(start)!;
            var stdout = process.StandardOutput.ReadToEndAsync(timeout.Token);
            var stderr = process.StandardError.ReadToEndAsync(timeout.Token);

            try
            {
                await process.WaitForExitAsync(timeout.Token);
            }
            catch (OperationCanceledException)
            {
                // Test-owned child processes must not survive a timed-out acceptance run.
                process.Kill(entireProcessTree: true);
                throw;
            }
            Assert.True(process.ExitCode == 0, await stderr);
            using var proof = JsonDocument.Parse(await stdout);
            Assert.False(proof.RootElement.GetProperty("privateKeyExportable").GetBoolean());
            var installation = proof.RootElement.GetProperty("installationId").GetGuid();
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OperationsDBContext>();
            var stored = await db.Tills.IgnoreQueryFilters().SingleAsync(item => item.TenantId == tenant && item.Id == invitation.DeviceId);
            Assert.Equal(installation, stored.InstallationId);
            Assert.Single((await Get<IReadOnlyList<EnrollmentAuditResponse>>(owner, "/enrollment-audit"))!, item => item.Action == "enrollment_completed");
        }
        finally
        {
            await host.StopAsync(CancellationToken.None);
        }
    }

    private async Task<(Guid Tenant, HttpClient Owner, EnrollmentInvitationResponse Invitation)> Prepare()
    {
        var tenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant);
        var owner = Client(tenant, Manage);
        var branch = await Post<BranchResponse>(owner, "/branches", new CreateBranchRequest("MAIN", "Main pharmacy"));
        var invitation = await Post<EnrollmentInvitationResponse>(owner, "/enrollments", new IssueEnrollmentRequest(branch.Id, "Front till"));
        return (tenant, owner, invitation);
    }
    private HttpClient Client(Guid tenant, string permissions, bool mfa = true)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TestAuthHandler.AuthenticationScheme);
        client.DefaultRequestHeaders.Add("X-Test-TenantId", tenant.ToString());
        client.DefaultRequestHeaders.Add("X-Test-Permissions", permissions);

        if (mfa)
        {
            client.DefaultRequestHeaders.Add("X-Test-Mfa", "true");
        }
        return client;
    }
    private HttpClient PairingClient(Guid tenant)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Tenant-Id", tenant.ToString());
        return client;
    }
    private static RedeemEnrollmentRequest Proof(Guid tenant, EnrollmentInvitationResponse invitation, ECDsa key)
    {
        return Sign(tenant, new RedeemEnrollmentRequest(invitation.DeviceId, Guid.CreateVersion7(), invitation.Token,
            Convert.ToBase64String(key.ExportSubjectPublicKeyInfo()), ""), key);
    }
    private static RedeemEnrollmentRequest Sign(Guid tenant, RedeemEnrollmentRequest request, ECDsa key)
    {
        var message = $"llanpharm-enrollment-v1\n{tenant:D}\n{request.DeviceId:D}\n{request.InstallationId:D}\n{request.Token}";
        return request with { Signature = Convert.ToBase64String(key.SignData(Encoding.UTF8.GetBytes(message), HashAlgorithmName.SHA256,
            DSASignatureFormat.IeeeP1363FixedFieldConcatenation)) };
    }
    private static async Task<T> Post<T>(HttpClient client, string suffix, object? body)
    {
        using var response = body is null ? await client.PostAsync(Root + suffix, null) : await client.PostAsJsonAsync(Root + suffix, body);
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        var envelope = await response.Content.ReadFromJsonAsync<AppResponse<T>>();
        Assert.True(envelope!.IsSuccess);
        return envelope.Data!;
    }
    private static async Task<T?> Get<T>(HttpClient client, string suffix)
    {
        using var response = await client.GetAsync(Root + suffix);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AppResponse<T>>())!.Data;
    }
    private sealed class FixedTenant(Guid id) : ICurrentTenantProvider
    {
        public Guid TenantId => id;
    }
    private sealed class FixedActor : ICurrentActorProvider
    {
        public string ActorId => "test-actor";
    }
}
