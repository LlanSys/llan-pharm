using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
namespace LP.SharedKernel.Features.Operations.StockJournal.Dtos;

public sealed record InventoryJournalPayload(int SchemaVersion, string Purpose, Guid OperationId, Guid TenantId, Guid BranchId, Guid DeviceId, Guid InstallationId, Guid WindowId, Guid AuthorityId, long Sequence, string PreviousHash, DateTimeOffset OccurredAt, string Reference, IReadOnlyList<JournalLine> Lines);
