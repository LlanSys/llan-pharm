using System.Security.Cryptography;
using System.Text;
using LP.Application.Features.Operations.ClinicalIntake;
using Microsoft.AspNetCore.DataProtection;

namespace LP.Infrastructure.Features.Operations.ClinicalIntake;

internal sealed class PrescriptionReleaseProtection(IDataProtectionProvider provider) : IPrescriptionReleaseProtection
{
    public byte[] Protect(Guid tenantId, Guid recordId, string document)
    {
        var bytes = Encoding.UTF8.GetBytes(document);

        try
        {
            return ForRecord(tenantId, recordId).Protect(bytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }

    public string? TryUnprotect(Guid tenantId, Guid recordId, byte[] document)
    {
        try
        {
            var plaintext = ForRecord(tenantId, recordId).Unprotect(document);

            try
            {
                return Encoding.UTF8.GetString(plaintext);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(plaintext);
            }
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private IDataProtector ForRecord(Guid tenantId, Guid recordId)
    {
        return provider.CreateProtector("LlanPharm.PrescriptionRelease.v1", tenantId.ToString("D"),
            recordId.ToString("D"));
    }
}
