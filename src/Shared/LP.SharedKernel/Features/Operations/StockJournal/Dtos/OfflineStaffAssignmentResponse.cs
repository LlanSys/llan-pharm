using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
namespace LP.SharedKernel.Features.Operations.StockJournal.Dtos;

public sealed record OfflineStaffAssignmentResponse(Guid Id, Guid BranchId, string ActorId, DateTimeOffset? RevokedAt, string Reason);
