using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using LP.Application.Features.Operations.ClinicalIntake;
using LP.Domain.Features.Operations.ClinicalIntake.Enums;
using LP.Infrastructure.Configuration;
using LP.Infrastructure.Contracts.Implementations.Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LP.Infrastructure.Features.Operations.ClinicalIntake;

internal sealed class PrescriptionEvidenceScanner(IOptions<PrescriptionEvidenceSettings> options,
    TimeProvider clock, ILogger<PrescriptionEvidenceScanner> logger) : IPrescriptionEvidenceScanner
{
    public async Task<PrescriptionScanResult> ScanAsync(Stream content, CancellationToken cancellationToken)
    {
        var config = options.Value;

        if (!config.ScannerEnabled)
        {
            return new PrescriptionScanResult(PrescriptionEvidenceStatus.RetryRequired, null, null);
        }

        var scanner = new ClamAvDocumentScanner(new ClamAvEndpoint(config.Host, config.Port, config.UseTls,
            config.TimeoutSeconds, config.MaxDefinitionsAgeHours, PrescriptionEvidenceLimits.MaxBytes), clock, logger);

        var result = await scanner.ScanAsync(content, cancellationToken).ConfigureAwait(false);
        var status = result.Verdict switch
        {
            ClamAvVerdict.Clean => PrescriptionEvidenceStatus.Clean,
            ClamAvVerdict.Unsafe or ClamAvVerdict.Blocked => PrescriptionEvidenceStatus.Blocked,
            _ => PrescriptionEvidenceStatus.RetryRequired
        };

        return new PrescriptionScanResult(status, result.Engine, result.Definitions);
    }
}
