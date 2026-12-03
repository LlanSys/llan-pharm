using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
namespace LP.SharedKernel.Features.Operations.StockJournal.Dtos;

public sealed record StockSettlementReceiptPayload(int SchemaVersion, string Purpose, Guid Id, Guid TenantId, Guid BranchId, Guid DeviceId, Guid InstallationId, Guid WindowId, string ManifestHash, int AllocationCount, long FinalSequence, string FinalHash, DateTimeOffset CompletedAt);
