using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
namespace LP.SharedKernel.Features.Operations.StockJournal.Dtos;

public sealed record JournalWindowResponse(Guid Id, Guid DeviceId, string Reference, string Purpose, long AcceptedSequence, string AcceptedHash, Guid? SettlementId, DateTimeOffset ExpiresAt);
