using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LP.Application.Features.Operations.StockJournal;
using LP.Application.Features.Operations.StockAuthority;
using LP.Domain.Features.IAM.Users.Entities;
using LP.Domain.Shared.Contracts.Common;
using LP.Persistence.Features.IAM.DataContext;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
using LP.SharedKernel.Features.Operations.StockJournal.Dtos;
using LP.Tests.Integration.TestFixtures;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
namespace LP.Tests.Integration.Features.Operations;

public sealed partial class StockFoundationTests
{
    private const string JournalRoot = "/api/v1/operations/stock-journal/";
    private async Task<JournalStaff> NewJournalStaff(Data data, WebApplicationFactory<Program>? server = null, bool active = true)
    {
        var owner = server ?? factory;
        var actor = Guid.CreateVersion7().ToString("D");

        await using (var scope = owner.Services.CreateAsyncScope())
        {
            var source = scope.ServiceProvider.GetRequiredService<IamDBContext>();
            var options = new DbContextOptionsBuilder<IamPostgreSqlDBContext>().UseNpgsql(source.Database.GetConnectionString()).Options;
            await using var db = new IamPostgreSqlDBContext(options, scope.ServiceProvider.GetRequiredService<TimeProvider>(), new JournalTenant(data.Tenant));
            db.Users.Add(new AppUser
            {
                Id = actor,
                TenantId = data.Tenant,
                UserName = actor,
                NormalizedUserName = actor.ToUpperInvariant(),
                Email = actor + "@example.test",
                NormalizedEmail = actor.ToUpperInvariant() + "@EXAMPLE.TEST",
                FirstName = "Synthetic",
                LastName = "Inventory staff",
                IsActive = active,
                EmailConfirmed = true,
                TwoFactorEnabled = true,
                SecurityStamp = Guid.CreateVersion7().ToString("D"),
                CreatedBy = "journal-test"
            });

            await db.SaveChangesAsync();
        }
        var staff = new JournalStaff(actor, owner.CreateClient());
        staff.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TestAuthHandler.AuthenticationScheme);
        staff.Client.DefaultRequestHeaders.Add("X-Test-TenantId", data.Tenant.ToString("D"));
        staff.Client.DefaultRequestHeaders.Add("X-Test-UserId", actor);
        staff.Client.DefaultRequestHeaders.Add("X-Test-Permissions", "stock.consume");
        staff.Client.DefaultRequestHeaders.Add("X-Test-Mfa", "true");
        return staff;
    }
    private static async Task<(Guid Window, Guid[] Grants)> ConsumableWindow(Data data, AuthorityDevice device, HttpClient? manager = null, params long[] quantities)
    {
        manager ??= data.Creator;
        var window = await Post(manager, "authority/windows", new OpenAuthorityWindowRequest(Guid.CreateVersion7(), device.Id, "INVENTORY-" + Guid.CreateVersion7().ToString("N"), 720, true));
        var ids = new List<Guid>();

        foreach (var quantity in quantities)
        {
            var id = Guid.CreateVersion7();
            ids.Add(await Post(manager, "authority/allocations", new IssueStockAllocationRequest(id, window, data.LocationId, data.BatchId, quantity, "GRANT-" + id.ToString("N"))));
        }
        return (window, ids.ToArray());
    }
    private static async Task<StaffKeyRequest> StaffRequest(AuthorityDevice device, Guid tenant, Guid window, JournalStaff staff)
    {
        var challenge = await SendAuthority<AllocationChallengeResponse>(device.Client, DeliveryRoot + "challenge", new AllocationChallengeRequest(device.Id, device.Installation, 0, window));
        var request = new StaffKeyRequest(Guid.CreateVersion7(), window, device.Id, device.Installation, Convert.ToBase64String(staff.Key.ExportSubjectPublicKeyInfo()), challenge.Challenge, "");
        return request with
        {
            Signature = Sign(device.Key, InventoryJournalProtocol.StaffFrame(tenant, request))
        };
    }
    private static async Task<Guid> AuthorizeJournalStaff(Data data, AuthorityDevice device, Guid window, JournalStaff staff, HttpClient? manager = null)
    {
        await Post(manager ?? data.Creator, "authority/staff-assignments", new AssignOfflineStaffRequest(Guid.CreateVersion7(), data.BranchId, staff.ActorId, "Synthetic reviewed assignment"));
        var request = await StaffRequest(device, data.Tenant, window, staff);
        return await Post(staff.Client, "authority/staff-authorities", request);
    }
    private static string Sign(ECDsa key, string text)
    {
        return Convert.ToBase64String(key.SignData(Encoding.UTF8.GetBytes(text), HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation));
    }

    private static SignedJournalEntry JournalEntry(Data data, AuthorityDevice device, Guid window, Guid authority, JournalStaff staff,
        long sequence, string previous, DateTimeOffset occurredAt, params JournalLine[] lines)
    {
        var payload = new InventoryJournalPayload(1, "inventory-quantity-use", Guid.CreateVersion7(), data.Tenant, data.BranchId, device.Id, device.Installation,
            window, authority, sequence, previous, occurredAt, "USE-" + Guid.CreateVersion7().ToString("N"), lines);

        var bytes = JsonSerializer.SerializeToUtf8Bytes(payload, JsonSerializerOptions.Web);
        return new SignedJournalEntry(Convert.ToBase64String(bytes), Convert.ToBase64String(staff.Key.SignData(bytes, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation)));
    }
    private static async Task<JournalDeviceProof> JournalProof(AuthorityDevice device, Guid tenant, Guid window, string action, string hash)
    {
        var challenge = await SendAuthority<AllocationChallengeResponse>(device.Client, DeliveryRoot + "challenge", new AllocationChallengeRequest(device.Id, device.Installation, 0, window));
        var proof = new JournalDeviceProof(window, device.Id, device.Installation, challenge.Challenge, "");
        return proof with
        {
            Signature = Sign(device.Key, InventoryJournalProtocol.DeviceFrame(tenant, proof, action, hash))
        };
    }
    private static async Task<UploadInventoryJournalRequest> UploadRequest(AuthorityDevice device, Guid tenant, Guid window, params SignedJournalEntry[] entries)
    {
        return new(await JournalProof(device, tenant, window, "upload", InventoryJournalProtocol.BatchHash(entries)), entries);
    }

    private static async Task<SettleInventoryWindowRequest> SettlementRequest(AuthorityDevice device, Guid tenant, Guid window, Guid[] grants, long sequence, string hash)
    {
        var dummy = new JournalDeviceProof(window, device.Id, device.Installation, "", "");
        var request = new SettleInventoryWindowRequest(Guid.CreateVersion7(), dummy, StockBudgetReturnProtocol.Manifest(grants), grants.Length, sequence, hash);
        return request with
        {
            Proof = await JournalProof(device, tenant, window, "settle", InventoryJournalProtocol.SettlementHash(request))
        };
    }
    private static JournalWatermarkPayload JournalWatermark(JournalSignedResponse response)
    {
        return Assert.IsType<JournalWatermarkPayload>(InventoryJournalProtocol.ReadSigned<JournalWatermarkPayload>(response.Envelope, response.VerificationKeys));
    }

    private sealed class JournalTenant(Guid tenant) : ICurrentTenantProvider
    {
        public Guid TenantId => tenant;
    }
    private sealed class JournalStaff(string actorId, HttpClient client) : IDisposable
    {
        public string ActorId { get; } = actorId;
        public HttpClient Client { get; } = client;
        public ECDsa Key { get; } = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        public void Dispose()
        {
            Key.Dispose();
            Client.Dispose();
        }
    }
}
