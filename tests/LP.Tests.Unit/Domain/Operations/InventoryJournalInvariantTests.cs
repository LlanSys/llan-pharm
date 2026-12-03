using System.Text.Json;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
using System.Security.Cryptography;
using System.Text;
using LP.Application.Features.Operations.StockJournal;
using LP.Domain.Features.Operations.StockAuthority.Entities;
using LP.SharedKernel.Features.Operations.StockJournal.Dtos;
namespace LP.Tests.Unit.Domain.Operations;

public sealed class InventoryJournalInvariantTests
{
    private static readonly DateTimeOffset Instant = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
    [Fact]
    public void BudgetOnlyWindowsCannotAcquireAConsumptionJournal()
    {
        var budget = Window(false);
        Assert.Equal("stock-budget-only", budget.Purpose);
        Assert.Throws<InvalidOperationException>(() => budget.AdvanceJournal(1, new string('0', 64), new string('A', 64)));
        Assert.Throws<InvalidOperationException>(() => budget.CloseAfterSettlement(Guid.CreateVersion7(), "actor", Instant));
    }
    [Fact]
    public void SequenceHashAndSettlementCannotReopenAnInventoryWindow()
    {
        var window = Window(true);
        window.AdvanceJournal(1, new string('0', 64), new string('A', 64));
        Assert.Throws<InvalidOperationException>(() => window.AdvanceJournal(1, new string('0', 64), new string('B', 64)));
        Assert.Throws<InvalidOperationException>(() => window.AdvanceJournal(2, new string('0', 64), new string('B', 64)));
        var expiry = window.ExpiresAt;
        window.CloseAfterSettlement(Guid.CreateVersion7(), "actor", Instant.AddHours(13));
        Assert.Equal(expiry, window.ExpiresAt);
        Assert.Throws<InvalidOperationException>(() => window.AdvanceJournal(2, new string('A', 64), new string('B', 64)));
        Assert.Throws<InvalidOperationException>(() => window.CloseAfterSettlement(Guid.CreateVersion7(), "actor", Instant));
    }
    [Fact]
    public void AcceptedConsumptionCannotExceedOriginalQuantityOrBeReplenished()
    {
        var grant = new StockAllocation(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), 10,
            "reference", "canonical", "actor", "key", "payload", "signature", Instant, Instant.AddHours(12));

        grant.Consume(7);
        Assert.Equal(7, grant.ConsumedQuantity);
        Assert.Throws<ArgumentOutOfRangeException>(() => grant.Consume(4));
        Assert.Throws<ArgumentOutOfRangeException>(() => grant.Consume(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => grant.Consume(-7));
        grant.Consume(3);
        Assert.Equal(grant.Quantity, grant.ConsumedQuantity);
    }
    [Fact]
    public void DeviceProofCannotCrossActionPayloadWindowOrTenant()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var publicKey = Convert.ToBase64String(key.ExportSubjectPublicKeyInfo());
        var tenant = Guid.CreateVersion7();
        var proof = new JournalDeviceProof(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "challenge", "");
        var frame = InventoryJournalProtocol.DeviceFrame(tenant, proof, "upload", new string('A', 64));
        var signature = Convert.ToBase64String(key.SignData(Encoding.UTF8.GetBytes(frame), HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation));
        Assert.True(InventoryJournalProtocol.VerifyText(publicKey, signature, frame));
        Assert.False(InventoryJournalProtocol.VerifyText(publicKey, signature, InventoryJournalProtocol.DeviceFrame(tenant, proof, "settle", new string('A', 64))));
        Assert.False(InventoryJournalProtocol.VerifyText(publicKey, signature, InventoryJournalProtocol.DeviceFrame(tenant, proof, "upload", new string('B', 64))));
        Assert.False(InventoryJournalProtocol.VerifyText(publicKey, signature, InventoryJournalProtocol.DeviceFrame(Guid.CreateVersion7(), proof, "upload", new string('A', 64))));
        Assert.False(InventoryJournalProtocol.VerifyText(publicKey, signature, InventoryJournalProtocol.DeviceFrame(tenant, proof with
        {
            WindowId = Guid.CreateVersion7()
        }, "upload", new string('A', 64))));

        Assert.False(InventoryJournalProtocol.ValidKey("invalid"));
        using var wrong = ECDsa.Create(ECCurve.NamedCurves.nistP384);
        Assert.False(InventoryJournalProtocol.ValidKey(Convert.ToBase64String(wrong.ExportSubjectPublicKeyInfo())));
    }
    [Fact]
    public void MalformedNestedRequestsAndUnboundedEnvelopesAreRejected()
    {
        Assert.False(new UploadInventoryJournalValidator().Validate(new UploadInventoryJournalCommand(null!)).IsValid);
        Assert.False(new SettleInventoryWindowValidator().Validate(new SettleInventoryWindowCommand(null!)).IsValid);
        var proof = new JournalDeviceProof(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "challenge", "signature");
        var batch = new UploadInventoryJournalRequest(proof, Enumerable.Repeat(new SignedJournalEntry("payload", "signature"), 51).ToArray());
        Assert.False(new UploadInventoryJournalValidator().Validate(new UploadInventoryJournalCommand(batch)).IsValid);
        Assert.Null(InventoryJournalProtocol.Decode<InventoryJournalPayload>("invalid"));
    }

    [Fact]
    public void LegacyBudgetWindowWireContentRemainsReplayCompatible()
    {
        var operation = Guid.CreateVersion7();
        var device = Guid.CreateVersion7();
        var request = new OpenAuthorityWindowRequest(operation, device, "LEGACY", 720);
        var legacy = JsonSerializer.Serialize(new
        {
            OperationId = operation,
            DeviceId = device,
            Reference = "LEGACY",
            DurationMinutes = 720
        });

        Assert.Equal(legacy, JsonSerializer.Serialize(request));
        Assert.False(JsonSerializer.Deserialize<OpenAuthorityWindowRequest>(legacy)!.Consumable);
        Assert.True(JsonSerializer.Deserialize<OpenAuthorityWindowRequest>(JsonSerializer.Serialize(request with
        {
            Consumable = true
        }))!.Consumable);
    }
    [Fact]
    public void UnknownAndDuplicateJournalFieldsCannotHideExtraStoredContent()
    {
        var payload = new InventoryJournalPayload(1, "inventory-quantity-use", Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(),
            Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), 1, new string('0', 64), Instant, "USE-1", [new JournalLine(Guid.CreateVersion7(), 1)]);

        var json = JsonSerializer.Serialize(payload, JsonSerializerOptions.Web);
        static string Encode(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value));
        Assert.NotNull(InventoryJournalProtocol.Decode<InventoryJournalPayload>(Encode(json)));
        Assert.Null(InventoryJournalProtocol.Decode<InventoryJournalPayload>(Encode(json[..^1] + ",\"hiddenNotes\":\"not inventory data\"}")));
        Assert.Null(InventoryJournalProtocol.Decode<InventoryJournalPayload>(Encode(json.Replace("\"schemaVersion\":1", "\"schemaVersion\":1,\"schemaVersion\":1", StringComparison.Ordinal))));
        Assert.Null(InventoryJournalProtocol.Decode<InventoryJournalPayload>(Encode(json.Replace("\"quantity\":1", "\"quantity\":1,\"quantity\":1", StringComparison.Ordinal))));
    }
    private static StockAuthorityWindow Window(bool consumable)
    {
        return new(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "shift", "canonical", "actor", Instant, 720, consumable);
    }
}
