using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
namespace LP.Application.Features.Operations.StockAuthority;

public static class StockBudgetReturnProtocol
{
    public const int MaximumAllocations = 5000;
    public static string Manifest(IEnumerable<Guid> allocationIds)
    {
        var ids = allocationIds.Select(id => id.ToString("D")).Order(StringComparer.Ordinal).ToArray();

        if (ids.Length is < 1 or > MaximumAllocations || ids.Distinct(StringComparer.Ordinal).Count() != ids.Length)
        {
            throw new ArgumentException("A bounded unique allocation manifest is required.", nameof(allocationIds));
        }
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", ids))));
    }
    public static string Frame(Guid tenantId, UnusedBudgetReturnProof proof)
    {
        return FormattableString.Invariant($"llanpharm-unused-budget-return-v1\n{tenantId:D}\n{proof.DeviceId:D}\n{proof.InstallationId:D}\n{proof.WindowId:D}\n{proof.ReturnId:D}\n{proof.ManifestHash}\n{proof.AllocationCount}\n{proof.Challenge}");
    }
    public static bool Verify(Guid tenantId, UnusedBudgetReturnProof proof, string publicKey)
    {
        try
        {
            using var key = ECDsa.Create();
            var encoded = Convert.FromBase64String(publicKey);
            key.ImportSubjectPublicKeyInfo(encoded, out var read);
            return read == encoded.Length && key.ExportParameters(false).Curve.Oid.Value == ECCurve.NamedCurves.nistP256.Oid.Value
                && key.VerifyData(Encoding.UTF8.GetBytes(Frame(tenantId, proof)), Convert.FromBase64String(proof.Signature),
                    HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        }
        catch (Exception error) when (error is CryptographicException or FormatException or ArgumentException)
        {
            // Invalid installation proof is translated to denial without logging ceremony material.
            return false;
        }
    }
    public static StockAllocationPayload? ReadBudget(StockSignedEnvelope envelope, IReadOnlyDictionary<string, string> keys)
    {
        try
        {
            if (!keys.TryGetValue(envelope.KeyId, out var encodedKey))
            {
                return null;
            }
            using var key = ECDsa.Create();
            var encoded = Convert.FromBase64String(encodedKey);
            key.ImportSubjectPublicKeyInfo(encoded, out var read);
            var payload = Convert.FromBase64String(envelope.Payload);

            if (read != encoded.Length || key.ExportParameters(false).Curve.Oid.Value != ECCurve.NamedCurves.nistP256.Oid.Value
                || !key.VerifyData(payload, Convert.FromBase64String(envelope.Signature), HashAlgorithmName.SHA256,
                    DSASignatureFormat.IeeeP1363FixedFieldConcatenation))
            {
                return null;
            }
            var budget = JsonSerializer.Deserialize<StockAllocationPayload>(payload, JsonSerializerOptions.Web);
            return budget is { SchemaVersion: 1, Purpose: "stock-budget-only", PolicyVersion: "pilot-12h-v1" } ? budget : null;
        }
        catch (Exception error) when (error is CryptographicException or FormatException or ArgumentException or JsonException)
        {
            // Unsupported or corrupted retained budget evidence cannot authorize a release.
            return null;
        }
    }
}
