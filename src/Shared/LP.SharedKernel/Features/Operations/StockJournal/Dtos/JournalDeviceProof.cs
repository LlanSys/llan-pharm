using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
namespace LP.SharedKernel.Features.Operations.StockJournal.Dtos;

public sealed record JournalDeviceProof(Guid WindowId, Guid DeviceId, Guid InstallationId, string Challenge, string Signature);
