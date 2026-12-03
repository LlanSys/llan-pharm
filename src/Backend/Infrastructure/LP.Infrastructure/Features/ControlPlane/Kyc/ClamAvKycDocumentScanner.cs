using LP.Application.Features.ControlPlane.Kyc.Contracts;
using LP.Infrastructure.Configuration;
using LP.Infrastructure.Contracts.Implementations.Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LP.Infrastructure.Features.ControlPlane.Kyc;

internal sealed class ClamAvKycDocumentScanner(
    IOptions<KycDocumentSafetySettings> options,
    IOptions<KycDocumentStorageSettings> storageOptions,
    TimeProvider clock,
    ILogger<ClamAvKycDocumentScanner> logger) : IKycDocumentScanner
{
    public async Task<KycScanResult> ScanAsync(Stream content, CancellationToken cancellationToken)
    {
        var config = options.Value;
        var scanner = new ClamAvDocumentScanner(new ClamAvEndpoint(config.Host, config.Port, config.UseTls,
            config.TimeoutSeconds, config.MaxDefinitionsAgeHours, storageOptions.Value.MaxFileBytes), clock, logger);

        var result = await scanner.ScanAsync(content, cancellationToken).ConfigureAwait(false);
        var verdict = result.Verdict switch
        {
            ClamAvVerdict.Clean => KycScanVerdict.Clean,
            ClamAvVerdict.Unsafe => KycScanVerdict.Unsafe,
            ClamAvVerdict.Blocked => KycScanVerdict.Blocked,
            _ => KycScanVerdict.Unavailable
        };

        return new KycScanResult(verdict, result.Engine, result.Definitions, result.DefinitionsAt, result.Reason);
    }
}
