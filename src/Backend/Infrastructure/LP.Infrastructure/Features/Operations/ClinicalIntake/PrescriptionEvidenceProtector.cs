using System.Security.Cryptography;
using LP.Application.Features.Operations.ClinicalIntake;
using Microsoft.AspNetCore.DataProtection;

namespace LP.Infrastructure.Features.Operations.ClinicalIntake;

internal sealed class PrescriptionEvidenceProtector(IDataProtectionProvider provider) : IPrescriptionEvidenceProtector
{
    public byte[] Protect(Guid tenantId, Guid evidenceId, byte[] content)
    {
        return Create(tenantId, evidenceId).Protect(content);
    }

    public byte[]? TryUnprotect(Guid tenantId, Guid evidenceId, byte[] content)
    {
        try
        {
            return Create(tenantId, evidenceId).Unprotect(content);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private IDataProtector Create(Guid tenantId, Guid evidenceId)
    {
        return provider.CreateProtector("LlanPharm.PrescriptionEvidence.v1", tenantId.ToString("D"),
            evidenceId.ToString("D"));
    }
}
