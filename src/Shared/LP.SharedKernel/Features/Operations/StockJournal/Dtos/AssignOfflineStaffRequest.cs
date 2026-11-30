using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
namespace LP.SharedKernel.Features.Operations.StockJournal.Dtos;

public sealed record AssignOfflineStaffRequest(Guid OperationId, Guid BranchId, string ActorId, string Reason);
