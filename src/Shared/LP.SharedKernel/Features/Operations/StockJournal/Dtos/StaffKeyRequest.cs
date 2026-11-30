using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
namespace LP.SharedKernel.Features.Operations.StockJournal.Dtos;

public sealed record StaffKeyRequest(Guid OperationId, Guid WindowId, Guid DeviceId, Guid InstallationId, string PublicKey, string Challenge, string Signature);
