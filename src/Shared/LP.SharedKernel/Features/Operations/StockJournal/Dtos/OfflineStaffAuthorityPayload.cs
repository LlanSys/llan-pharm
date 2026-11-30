using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
namespace LP.SharedKernel.Features.Operations.StockJournal.Dtos;

public sealed record OfflineStaffAuthorityPayload(int SchemaVersion, string Purpose, Guid Id, Guid AssignmentId, Guid TenantId, Guid BranchId, Guid DeviceId, Guid InstallationId, Guid WindowId, string ActorId, string PublicKey, DateTimeOffset IssuedAt, DateTimeOffset ExpiresAt, string PolicyVersion);
