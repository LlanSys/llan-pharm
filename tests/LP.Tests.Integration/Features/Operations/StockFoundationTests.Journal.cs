using System.Security.Cryptography;
using System.Text.Json;
using System.Net;
using System.Net.Http.Json;
using LP.Application.Features.Operations.StockJournal;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
using LP.SharedKernel.Features.Operations.StockJournal.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
namespace LP.Tests.Integration.Features.Operations;

public sealed partial class StockFoundationTests
{
    [Fact]
    public async Task InventoryJournalConservesStockAndSettlesOnlyItsRemainingReservation()
    {
        using var data = await Prepare();
        await Open(data, 100);
        using var device = await RegisterDevice(data, "Inventory till");
        using var staff = await NewJournalStaff(data);
        var (window, grants) = await ConsumableWindow(data, device, quantities: [40, 20]);
        var authority = await AuthorizeJournalStaff(data, device, window, staff);
        var entry = JournalEntry(data, device, window, authority, staff, 1, new string('0', 64), TimeProvider.System.GetUtcNow(), new JournalLine(grants[0], 10), new JournalLine(grants[1], 5));
        var upload = await UploadRequest(device, data.Tenant, window, entry);
        var accepted = JournalWatermark(await SendAuthority<JournalSignedResponse>(device.Client, JournalRoot + "upload", upload));
        Assert.Equal(1, accepted.AcceptedSequence);
        Assert.Equal(InventoryJournalProtocol.EntryHash(entry), accepted.AcceptedHash);
        Assert.Equal(InventoryJournalProtocol.TextHash(InventoryJournalProtocol.DeviceFrame(data.Tenant, upload.Proof, "upload", InventoryJournalProtocol.BatchHash(upload.Entries))), accepted.RequestHash);
        var position = Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items);
        Assert.Equal(85, position.Quantity);
        Assert.Equal(45, position.HeldQuantity);
        Assert.Equal(40, position.UnallocatedQuantity);
        Assert.Equal(staff.ActorId, Assert.Single((await Read<MovementResponse>(data.Creator, "movements")).Items, x => x.Delta == -15).ActorId);
        await SendAuthority<JournalSignedResponse>(device.Client, JournalRoot + "upload", await UploadRequest(device, data.Tenant, window, entry));
        Assert.Equal(85, Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items).Quantity);
        var repeatedReference = InventoryJournalProtocol.Decode<InventoryJournalPayload>(entry.Payload)! with
        {
            OperationId = Guid.CreateVersion7(),
            Sequence = 2,
            PreviousHash = accepted.AcceptedHash
        };

        var repeatedBytes = JsonSerializer.SerializeToUtf8Bytes(repeatedReference, JsonSerializerOptions.Web);
        var repeatedWire = new SignedJournalEntry(Convert.ToBase64String(repeatedBytes), Convert.ToBase64String(staff.Key.SignData(repeatedBytes, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation)));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await device.Client.PostAsJsonAsync(JournalRoot + "upload", await UploadRequest(device, data.Tenant, window, repeatedWire))).StatusCode);
        var settlement = await SettlementRequest(device, data.Tenant, window, grants, 1, accepted.AcceptedHash);
        var closed = JournalWatermark(await SendAuthority<JournalSignedResponse>(device.Client, JournalRoot + "settle", settlement));
        Assert.NotNull(closed.Settlement);
        await SendAuthority<JournalSignedResponse>(device.Client, JournalRoot + "settle", settlement);
        position = Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items);
        Assert.Equal(85, position.Quantity);
        Assert.Equal(0, position.HeldQuantity);
        var late = JournalEntry(data, device, window, authority, staff, 2, accepted.AcceptedHash, TimeProvider.System.GetUtcNow(), new JournalLine(grants[0], 1));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await device.Client.PostAsJsonAsync(JournalRoot + "upload", await UploadRequest(device, data.Tenant, window, late))).StatusCode);
        Assert.All((await Download(device, data.Tenant)).Items, x => { Assert.Equal("Settled", x.State); Assert.NotNull(x.SettlementReceipt); });
    }
    [Fact]
    public async Task InvalidSecondEntryCannotPartiallyPostTheFirstAndSequenceForksAreRefused()
    {
        using var data = await Prepare();
        await Open(data, 100);
        using var device = await RegisterDevice(data, "Atomic till");
        using var staff = await NewJournalStaff(data);
        var (window, grants) = await ConsumableWindow(data, device, quantities: [10]);
        var authority = await AuthorizeJournalStaff(data, device, window, staff);
        var now = TimeProvider.System.GetUtcNow();
        var first = JournalEntry(data, device, window, authority, staff, 1, new string('0', 64), now, new JournalLine(grants[0], 4));
        var bad = JournalEntry(data, device, window, authority, staff, 2, InventoryJournalProtocol.EntryHash(first), now, new JournalLine(grants[0], 100));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await device.Client.PostAsJsonAsync(JournalRoot + "upload", await UploadRequest(device, data.Tenant, window, first, bad))).StatusCode);
        var position = Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items);
        Assert.Equal(100, position.Quantity);
        Assert.Equal(10, position.HeldQuantity);
        await SendAuthority<JournalSignedResponse>(device.Client, JournalRoot + "upload", await UploadRequest(device, data.Tenant, window, first));
        var fork = JournalEntry(data, device, window, authority, staff, 1, new string('0', 64), now, new JournalLine(grants[0], 1));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await device.Client.PostAsJsonAsync(JournalRoot + "upload", await UploadRequest(device, data.Tenant, window, fork))).StatusCode);
        var incomplete = await SettlementRequest(device, data.Tenant, window, grants, 0, new string('0', 64));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await device.Client.PostAsJsonAsync(JournalRoot + "settle", incomplete)).StatusCode);
        Assert.Equal(6, Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items).HeldQuantity);
    }
    [Fact]
    public async Task CompetingInventoryUploadsHaveOneQuantityEffect()
    {
        using var data = await Prepare();
        await Open(data, 100);
        using var device = await RegisterDevice(data, "Race till");
        using var staff = await NewJournalStaff(data);
        var (window, grants) = await ConsumableWindow(data, device, quantities: [10]);
        var authority = await AuthorizeJournalStaff(data, device, window, staff);
        var now = TimeProvider.System.GetUtcNow();
        var one = await UploadRequest(device, data.Tenant, window, JournalEntry(data, device, window, authority, staff, 1, new string('0', 64), now, new JournalLine(grants[0], 6)));
        var two = await UploadRequest(device, data.Tenant, window, JournalEntry(data, device, window, authority, staff, 1, new string('0', 64), now, new JournalLine(grants[0], 7)));
        var responses = await Task.WhenAll(device.Client.PostAsJsonAsync(JournalRoot + "upload", one), device.Client.PostAsJsonAsync(JournalRoot + "upload", two));

        try
        {
            Assert.Single(responses, x => x.IsSuccessStatusCode);
            Assert.Single(responses, x => x.StatusCode == HttpStatusCode.UnprocessableEntity);
        }
        finally
        {
            foreach (var response in responses)
            {
                response.Dispose();
            }
        }
        var balance = Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items);
        Assert.True(balance.Quantity is 93 or 94);
        Assert.Equal(90, balance.UnallocatedQuantity);
    }
    [Fact]
    public async Task OfflineStaffRequiresLiveHumanAssignmentSelfIdentityMfaAndExplicitPermission()
    {
        using var data = await Prepare();
        using var disabled = await NewJournalStaff(data, active: false);
        using var staff = await NewJournalStaff(data);
        using var other = await NewJournalStaff(data);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await data.Creator.PostAsJsonAsync(Root + "authority/staff-assignments", new AssignOfflineStaffRequest(Guid.CreateVersion7(), data.BranchId, disabled.ActorId, "Inactive"))).StatusCode);
        using var viewer = Client(data.Tenant, "viewer", "stock.view");
        using var noMfa = Client(data.Tenant, "manager", Permissions, false);
        var assign = new AssignOfflineStaffRequest(Guid.CreateVersion7(), data.BranchId, staff.ActorId, "Reviewed");
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsJsonAsync(Root + "authority/staff-assignments", assign)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await noMfa.PostAsJsonAsync(Root + "authority/staff-assignments", assign)).StatusCode);
        await Post(data.Creator, "authority/staff-assignments", assign);
        await Open(data, 100);
        using var device = await RegisterDevice(data, "Identity till");
        var (window, grants) = await ConsumableWindow(data, device, quantities: [20]);
        var request = await StaffRequest(device, data.Tenant, window, staff);
        Assert.Equal(HttpStatusCode.Forbidden, (await data.Creator.PostAsJsonAsync(Root + "authority/staff-authorities", request)).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await other.Client.PostAsJsonAsync(Root + "authority/staff-authorities", request)).StatusCode);
        var authority = await Post(staff.Client, "authority/staff-authorities", request);
        Assert.Equal(authority, await Post(staff.Client, "authority/staff-authorities", request));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await other.Client.GetAsync(Root + $"authority/staff-authorities/{authority:D}")).StatusCode);
        var forged = JournalEntry(data, device, window, authority, other, 1, new string('0', 64), TimeProvider.System.GetUtcNow(), new JournalLine(grants[0], 1));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await device.Client.PostAsJsonAsync(JournalRoot + "upload", await UploadRequest(device, data.Tenant, window, forged))).StatusCode);
        Assert.Equal(100, Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items).Quantity);
    }
    [Fact]
    public async Task ExpiredStaffBlocksNewWorkButValidHistoricalConsumptionCanUploadLate()
    {
        using var data = await Prepare();
        await Open(data, 100);
        var clock = new AuthorityClock(TimeProvider.System.GetUtcNow());
        using var server = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(clock)));
        using var manager = AuthorityManager(server, data.Tenant);
        using var staff = await NewJournalStaff(data, server);
        using var device = await RegisterDevice(data, "Late till", server);
        var (window, grants) = await ConsumableWindow(data, device, manager, 40);
        var authority = await AuthorizeJournalStaff(data, device, window, staff, manager);
        var captured = clock.GetUtcNow().AddSeconds(1);
        var entry = JournalEntry(data, device, window, authority, staff, 1, new string('0', 64), captured, new JournalLine(grants[0], 7));
        clock.Advance(TimeSpan.FromHours(13));
        Assert.Equal(40, Assert.Single((await Read<BalanceResponse>(manager, "balances")).Items).HeldQuantity);
        await SendAuthority<JournalSignedResponse>(device.Client, JournalRoot + "upload", await UploadRequest(device, data.Tenant, window, entry));
        var late = JournalEntry(data, device, window, authority, staff, 2, InventoryJournalProtocol.EntryHash(entry), clock.GetUtcNow(), new JournalLine(grants[0], 1));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await device.Client.PostAsJsonAsync(JournalRoot + "upload", await UploadRequest(device, data.Tenant, window, late))).StatusCode);
        var position = Assert.Single((await Read<BalanceResponse>(manager, "balances")).Items);
        Assert.Equal(93, position.Quantity);
        Assert.Equal(33, position.HeldQuantity);
        var closed = await SettlementRequest(device, data.Tenant, window, grants, 1, InventoryJournalProtocol.EntryHash(entry));
        await SendAuthority<JournalSignedResponse>(device.Client, JournalRoot + "settle", closed);
        Assert.Equal(0, Assert.Single((await Read<BalanceResponse>(manager, "balances")).Items).HeldQuantity);
    }
    [Fact]
    public async Task StaffRevocationPreservesEarlierHistoryAndRefusesLaterCapture()
    {
        using var data = await Prepare();
        await Open(data, 100);
        var clock = new AuthorityClock(TimeProvider.System.GetUtcNow());
        using var server = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(clock)));
        using var manager = AuthorityManager(server, data.Tenant);
        using var staff = await NewJournalStaff(data, server);
        using var device = await RegisterDevice(data, "Revoked staff till", server);
        var (window, grants) = await ConsumableWindow(data, device, manager, 40);
        var authority = await AuthorizeJournalStaff(data, device, window, staff, manager);
        var earlier = JournalEntry(data, device, window, authority, staff, 1, new string('0', 64), clock.GetUtcNow().AddSeconds(1), new JournalLine(grants[0], 3));
        clock.Advance(TimeSpan.FromHours(1));
        var assignment = Assert.Single((await Read<OfflineStaffAssignmentResponse>(manager, "authority/staff-assignments")).Items);
        await Post(manager, $"authority/staff-assignments/{assignment.Id:D}/revoke", new AuthorityReasonRequest("Access ended"));
        await SendAuthority<JournalSignedResponse>(device.Client, JournalRoot + "upload", await UploadRequest(device, data.Tenant, window, earlier));
        var later = JournalEntry(data, device, window, authority, staff, 2, InventoryJournalProtocol.EntryHash(earlier), clock.GetUtcNow().AddSeconds(1), new JournalLine(grants[0], 1));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await device.Client.PostAsJsonAsync(JournalRoot + "upload", await UploadRequest(device, data.Tenant, window, later))).StatusCode);
        Assert.Equal(97, Assert.Single((await Read<BalanceResponse>(manager, "balances")).Items).Quantity);
    }
    [Fact]
    public async Task JournalTransportCannotBorrowReadProofForeignScopeOrIncompleteManifest()
    {
        using var data = await Prepare();
        await Open(data, 100);
        using var staff = await NewJournalStaff(data);
        using var device = await RegisterDevice(data, "Transport till");
        var (window, grants) = await ConsumableWindow(data, device, quantities: [20, 10]);
        var authority = await AuthorizeJournalStaff(data, device, window, staff);
        var entry = JournalEntry(data, device, window, authority, staff, 1, new string('0', 64), TimeProvider.System.GetUtcNow(), new JournalLine(grants[0], 2));
        var request = await UploadRequest(device, data.Tenant, window, entry);
        var readFrame = $"llanpharm-stock-read-v1\n{data.Tenant:D}\n{device.Id:D}\n{device.Installation:D}\n0\n{request.Proof.Challenge}";
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await device.Client.PostAsJsonAsync(JournalRoot + "upload", request with
        {
            Proof = request.Proof with
            {
                Signature = Sign(device.Key, readFrame)
            }
        })).StatusCode);

        var foreign = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(foreign);
        using var outsider = factory.CreateClient();
        outsider.DefaultRequestHeaders.Add("X-Tenant-Id", foreign.ToString("D"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await outsider.PostAsJsonAsync(JournalRoot + "upload", request)).StatusCode);
        var partial = await SettlementRequest(device, data.Tenant, window, [grants[0]], 0, new string('0', 64));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await device.Client.PostAsJsonAsync(JournalRoot + "settle", partial)).StatusCode);
        Assert.Equal(30, Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items).HeldQuantity);
    }
    [Fact]
    public async Task OneInventoryWindowCannotConsumeOrReleaseAnotherTillsGrant()
    {
        using var data = await Prepare();
        await Open(data, 100);
        using var staff = await NewJournalStaff(data);
        using var first = await RegisterDevice(data, "First inventory till");
        using var second = await RegisterDevice(data, "Second inventory till");
        var (window, grants) = await ConsumableWindow(data, first, quantities: [40]);
        var (other, otherGrants) = await ConsumableWindow(data, second, quantities: [30]);
        var authority = await AuthorizeJournalStaff(data, first, window, staff);
        var theft = JournalEntry(data, first, window, authority, staff, 1, new string('0', 64), TimeProvider.System.GetUtcNow(), new JournalLine(otherGrants[0], 1));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await first.Client.PostAsJsonAsync(JournalRoot + "upload", await UploadRequest(first, data.Tenant, window, theft))).StatusCode);
        await SendAuthority<JournalSignedResponse>(first.Client, JournalRoot + "settle", await SettlementRequest(first, data.Tenant, window, grants, 0, new string('0', 64)));
        var position = Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items);
        Assert.Equal(100, position.Quantity);
        Assert.Equal(30, position.HeldQuantity);
        Assert.Equal(other, Assert.Single((await Read<JournalWindowResponse>(data.Creator, "authority/inventory-windows")).Items, x => x.SettlementId == null).Id);
    }
    [Fact]
    public async Task BudgetOnlyPolicyCannotBeSpentByAnInventoryStaffKey()
    {
        using var data = await Prepare();
        await Open(data, 100);
        using var staff = await NewJournalStaff(data);
        using var device = await RegisterDevice(data, "Budget till");
        var (window, grants) = await BudgetWindow(data, device, 20);
        await Post(data.Creator, "authority/staff-assignments", new AssignOfflineStaffRequest(Guid.CreateVersion7(), data.BranchId, staff.ActorId, "Reviewed"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await staff.Client.PostAsJsonAsync(Root + "authority/staff-authorities", await StaffRequest(device, data.Tenant, window, staff))).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await device.Client.PostAsJsonAsync(JournalRoot + "settle", await SettlementRequest(device, data.Tenant, window, grants, 0, new string('0', 64)))).StatusCode);
        Assert.Equal(20, Assert.Single((await Read<BalanceResponse>(data.Creator, "balances")).Items).HeldQuantity);
    }

}
