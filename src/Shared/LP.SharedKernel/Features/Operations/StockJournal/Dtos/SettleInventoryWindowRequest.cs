using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
namespace LP.SharedKernel.Features.Operations.StockJournal.Dtos;

public sealed record SettleInventoryWindowRequest(Guid OperationId, JournalDeviceProof Proof, string ManifestHash, int AllocationCount, long FinalSequence, string FinalHash);
