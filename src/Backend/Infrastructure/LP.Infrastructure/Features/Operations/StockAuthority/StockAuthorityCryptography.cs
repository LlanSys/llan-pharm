using LP.Application.Features.Operations.StockAuthority.Contracts;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text.Json;
namespace LP.Infrastructure.Features.Operations.StockAuthority;

internal sealed class StockAuthorityCryptography : IStockAuthorityCryptography
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly IDataProtector _challenge;
    private readonly byte[]? _key;
    public bool Configured => _key is not null;
    public string KeyId
    {
        get;
    }
    public IReadOnlyDictionary<string, string> VerificationKeys
    {
        get;
    }
    public StockAuthorityCryptography(IOptions<StockAuthoritySettings> options, IDataProtectionProvider protection)
    {
        _challenge = protection.CreateProtector("LP.StockAuthority.ReadChallenge.v1");
        var settings = options.Value;
        KeyId = settings.KeyId;
        var keys = new Dictionary<string, string>(settings.VerificationKeys, StringComparer.Ordinal);

        if (settings.Enabled)
        {
            try
            {
                _key = Convert.FromBase64String(settings.PrivateKeyPkcs8);
                using var key = ECDsa.Create();
                key.ImportPkcs8PrivateKey(_key, out var read);

                if (read != _key.Length || key.ExportParameters(false).Curve.Oid.Value != ECCurve.NamedCurves.nistP256.Oid.Value)
                {
                    throw new CryptographicException();
                }
                var publicKey = Convert.ToBase64String(key.ExportSubjectPublicKeyInfo());

                if (keys.TryGetValue(KeyId, out var prior) && prior != publicKey)
                {
                    throw new CryptographicException();
                }
                keys[KeyId] = publicKey;

                foreach (var encoded in keys.Values)
                {
                    using var verification = ECDsa.Create();
                    var bytes = Convert.FromBase64String(encoded);
                    verification.ImportSubjectPublicKeyInfo(bytes, out var count);

                    if (count != bytes.Length || verification.ExportParameters(false).Curve.Oid.Value != ECCurve.NamedCurves.nistP256.Oid.Value)
                    {
                        throw new CryptographicException();
                    }
                }
            }
            catch (Exception error) when (error is CryptographicException or FormatException or ArgumentException)
            {
                // Configuration material is deliberately excluded from exception messages and logs.
                throw new OptionsValidationException(StockAuthoritySettings.SectionName, typeof(StockAuthoritySettings),
                    ["StockAuthority requires a valid P-256 PKCS#8 key and consistent verification-key identifiers."]);
            }
        }
        VerificationKeys = keys;
    }
    public StockSignedEnvelope Sign<T>(T payload)
    {
        if (_key is null)
        {
            throw new InvalidOperationException("Stock authority signing is disabled.");
        }
        var bytes = JsonSerializer.SerializeToUtf8Bytes(payload, Json);
        using var key = ECDsa.Create();
        key.ImportPkcs8PrivateKey(_key, out _);
        var signature = key.SignData(bytes, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        return new StockSignedEnvelope(KeyId, Convert.ToBase64String(bytes), Convert.ToBase64String(signature));
    }
    public string Challenge(Guid tenant, AllocationChallengeRequest request, DateTimeOffset now)
    {
        var data = new ReadChallenge(tenant, request.DeviceId, request.InstallationId, request.Page, now,
            now.AddMinutes(2), Convert.ToHexString(RandomNumberGenerator.GetBytes(32)), request.WindowId);

        return _challenge.Protect(JsonSerializer.Serialize(data, Json));
    }
    public bool VerifyChallenge(Guid tenant, DownloadAllocationsRequest request, DateTimeOffset now)
    {
        try
        {
            var data = JsonSerializer.Deserialize<ReadChallenge>(_challenge.Unprotect(request.Challenge), Json);
            return data is not null && data.Tenant == tenant && data.Device == request.DeviceId
                && data.Installation == request.InstallationId && data.Page == request.Page && data.WindowId == request.WindowId
                && now >= data.IssuedAt && now < data.ExpiresAt;
        }
        catch (Exception error) when (error is CryptographicException or JsonException or FormatException or ArgumentException)
        {
            // Invalid public proof is translated to a denied read, never to bearer authority.
            return false;
        }
    }
    private sealed record ReadChallenge(Guid Tenant, Guid Device, Guid Installation, int Page,
        DateTimeOffset IssuedAt, DateTimeOffset ExpiresAt, string Nonce, Guid? WindowId = null);
}
