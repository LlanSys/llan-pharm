using System.Security.Cryptography;
using System.Text;
using LP.Application.Features.Operations.ClinicalIntake;
using Microsoft.AspNetCore.DataProtection;

namespace LP.Infrastructure.Features.Operations.ClinicalIntake;

internal sealed class PrescriptionRegimenProtection(IDataProtectionProvider provider) : IPrescriptionRegimenProtection
{
    public byte[] Protect(Guid tenantId, Guid recordId, string document, bool review = false)
    {
        var bytes = Encoding.UTF8.GetBytes(document);

        try
        {
            return ForRecord(tenantId, recordId, review).Protect(bytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }

    public string? TryUnprotect(Guid tenantId, Guid recordId, byte[] document, bool review = false)
    {
        try
        {
            var plaintext = ForRecord(tenantId, recordId, review).Unprotect(document);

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

    private IDataProtector ForRecord(Guid tenantId, Guid recordId, bool review)
    {
        return provider.CreateProtector(review ? "LlanPharm.PrescriptionRegimenReview.v1" : "LlanPharm.PrescriptionRegimen.v1", tenantId.ToString("D"),
            recordId.ToString("D"));
    }
}
