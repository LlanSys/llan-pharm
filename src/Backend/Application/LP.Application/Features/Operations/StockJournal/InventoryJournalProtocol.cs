using System.Text.Json.Serialization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LP.SharedKernel.Features.Operations.StockJournal.Dtos;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
namespace LP.Application.Features.Operations.StockJournal;

public static class InventoryJournalProtocol
{
    private static readonly JsonSerializerOptions StrictJson = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        MaxDepth = 16
    };
    private static bool HasDuplicateFields(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var field in element.EnumerateObject())
            {
                if (!names.Add(field.Name) || HasDuplicateFields(field.Value))
                {
                    return true;
                }
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                if (HasDuplicateFields(item))
                {
                    return true;
                }
            }
        }
        return false;
    }
    public static string Hash(ReadOnlySpan<byte> bytes)
    {
        return Convert.ToHexString(SHA256.HashData(bytes));
    }

    public static string TextHash(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return Hash(Encoding.UTF8.GetBytes(value));
    }

    public static string EntryHash(SignedJournalEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return Hash(Convert.FromBase64String(entry.Payload));
    }

    public static string BatchHash(IReadOnlyList<SignedJournalEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        return TextHash(string.Join("\n", entries.Select(EntryHash)));
    }

    public static string DeviceFrame(Guid tenant, JournalDeviceProof proof, string action, string hash)
    {
        ArgumentNullException.ThrowIfNull(proof);
        return $"llanpharm-inventory-{action}-v1\n{tenant:D}\n{proof.DeviceId:D}\n{proof.InstallationId:D}\n{proof.WindowId:D}\n{hash}\n{proof.Challenge}";
    }

    public static string StaffFrame(Guid tenant, StaffKeyRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return $"llanpharm-staff-key-v1\n{tenant:D}\n{request.DeviceId:D}\n{request.InstallationId:D}\n{request.WindowId:D}\n{request.OperationId:D}\n{TextHash(request.PublicKey)}\n{request.Challenge}";
    }

    public static string SettlementHash(SettleInventoryWindowRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return TextHash(FormattableString.Invariant(
            $"{request.OperationId:D}\n{request.ManifestHash}\n{request.AllocationCount}\n{request.FinalSequence}\n{request.FinalHash}"));
    }

    public static bool VerifyText(string key, string signature, string message)
    {
        return Verify(key, signature, Encoding.UTF8.GetBytes(message));
    }

    public static bool ValidKey(string encoded)
    {
        try
        {
            using var key = ECDsa.Create();
            var bytes = Convert.FromBase64String(encoded);
            key.ImportSubjectPublicKeyInfo(bytes, out var read);
            return read == bytes.Length && key.ExportParameters(false).Curve.Oid.Value == ECCurve.NamedCurves.nistP256.Oid.Value;
        }
        catch (Exception error) when (error is CryptographicException or FormatException or ArgumentException) { return false; }
    }
    public static bool Verify(string encoded, string signature, byte[] payload)
    {
        try
        {
            using var key = ECDsa.Create();
            var bytes = Convert.FromBase64String(encoded);
            key.ImportSubjectPublicKeyInfo(bytes, out var read);
            return read == bytes.Length && key.ExportParameters(false).Curve.Oid.Value == ECCurve.NamedCurves.nistP256.Oid.Value
                && key.VerifyData(payload, Convert.FromBase64String(signature), HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        }
        catch (Exception error) when (error is CryptographicException or FormatException or ArgumentException) { return false; }
    }
    public static T? Decode<T>(string payload)
    {
        try
        {
            var bytes = Convert.FromBase64String(payload);
            using var document = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 16 });
            return HasDuplicateFields(document.RootElement) ? default : JsonSerializer.Deserialize<T>(bytes, StrictJson);
        }
        catch (Exception error) when (error is JsonException or FormatException or ArgumentException) { return default; }
    }
    public static T? ReadSigned<T>(StockSignedEnvelope envelope, IReadOnlyDictionary<string, string> keys)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        ArgumentNullException.ThrowIfNull(keys);

        try
        {
            return keys.TryGetValue(envelope.KeyId, out var key) && Verify(key, envelope.Signature, Convert.FromBase64String(envelope.Payload)) ? Decode<T>(envelope.Payload) : default;
        }
        catch (FormatException) { return default; }
    }
}
