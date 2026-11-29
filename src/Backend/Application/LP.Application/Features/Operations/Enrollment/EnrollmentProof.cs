using System.Security.Cryptography;
using System.Text;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
namespace LP.Application.Features.Operations.Enrollment;

public static class EnrollmentProof
{
    public static string HashToken(string token)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }

    public static bool Verify(Guid tenantId, RedeemEnrollmentRequest request)
    {
        try
        {
            using var key = ECDsa.Create();
            var encoded = Convert.FromBase64String(request.PublicKey);
            key.ImportSubjectPublicKeyInfo(encoded, out var read);
            var curve = key.ExportParameters(false).Curve.Oid.Value;

            if (read != encoded.Length || curve != ECCurve.NamedCurves.nistP256.Oid.Value)
            {
                return false;
            }
            var message = $"llanpharm-enrollment-v1\n{tenantId:D}\n{request.DeviceId:D}\n{request.InstallationId:D}\n{request.Token}";
            return key.VerifyData(Encoding.UTF8.GetBytes(message), Convert.FromBase64String(request.Signature),
                HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        }
        catch (Exception exception) when (exception is CryptographicException or FormatException or ArgumentException)
        {
            // Invalid public ceremony material is an expected failed proof; never log the pairing secret.
            return false;
        }
    }
}
