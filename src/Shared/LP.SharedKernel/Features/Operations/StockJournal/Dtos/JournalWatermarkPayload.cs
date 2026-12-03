using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
namespace LP.SharedKernel.Features.Operations.StockJournal.Dtos;

public sealed record JournalWatermarkPayload(int SchemaVersion, string Purpose, Guid TenantId, Guid BranchId, Guid DeviceId, Guid InstallationId, Guid WindowId, long AcceptedSequence, string AcceptedHash, DateTimeOffset ServerUtc, IReadOnlyList<JournalAuthorityState> Authorities, StockSignedEnvelope? Settlement, string RequestHash, IReadOnlyList<JournalGrantState> Grants);
