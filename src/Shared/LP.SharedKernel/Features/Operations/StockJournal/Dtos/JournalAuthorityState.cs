using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
namespace LP.SharedKernel.Features.Operations.StockJournal.Dtos;

public sealed record JournalAuthorityState(StockSignedEnvelope Authority, DateTimeOffset? RevokedAt);
