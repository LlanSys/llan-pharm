namespace LP.SharedKernel.Features.Operations.StockAuthority.Dtos;

public sealed record DownloadAllocationsRequest(Guid DeviceId, Guid InstallationId, int Page, string Challenge, string Signature, Guid? WindowId = null);
