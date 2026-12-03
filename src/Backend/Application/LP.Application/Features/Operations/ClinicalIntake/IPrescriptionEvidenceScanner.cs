namespace LP.Application.Features.Operations.ClinicalIntake;

public interface IPrescriptionEvidenceScanner
{
    Task<PrescriptionScanResult> ScanAsync(Stream content, CancellationToken cancellationToken);
}
