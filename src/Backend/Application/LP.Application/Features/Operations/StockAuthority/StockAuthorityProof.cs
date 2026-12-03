using System.Security.Cryptography;
using System.Text;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
namespace LP.Application.Features.Operations.StockAuthority;

public static class StockAuthorityProof
{
    public static string KeyHash(string publicKey)
    {
        return Convert.ToHexString(SHA256.HashData(Convert.FromBase64String(publicKey)));
    }
    public static string RequestHash(string challenge)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(challenge)));
    }
    public static bool Verify(Guid tenant, DownloadAllocationsRequest request, string publicKey)
    {
        try
        {
            using var key = ECDsa.Create();
            var bytes = Convert.FromBase64String(publicKey);
            key.ImportSubjectPublicKeyInfo(bytes, out var read);

            if (read != bytes.Length || key.ExportParameters(false).Curve.Oid.Value != ECCurve.NamedCurves.nistP256.Oid.Value)
            {
                return false;
            }
            var text = $"llanpharm-stock-read-v1\n{tenant:D}\n{request.DeviceId:D}\n{request.InstallationId:D}\n{request.Page}\n{request.Challenge}";
            return key.VerifyData(Encoding.UTF8.GetBytes(text), Convert.FromBase64String(request.Signature),
                HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        }
        catch (Exception error) when (error is FormatException or CryptographicException or ArgumentException)
        {
            // Invalid public ceremony material is an expected failed proof, never a logged request body.
            return false;
        }
    }
}
