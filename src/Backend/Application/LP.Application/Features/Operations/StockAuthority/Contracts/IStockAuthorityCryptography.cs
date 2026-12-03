using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
namespace LP.Application.Features.Operations.StockAuthority.Contracts;

public interface IStockAuthorityCryptography
{
    bool Configured
    {
        get;
    }
    string KeyId
    {
        get;
    }
    IReadOnlyDictionary<string, string> VerificationKeys
    {
        get;
    }
    StockSignedEnvelope Sign<T>(T payload);
    string Challenge(Guid tenant, AllocationChallengeRequest request, DateTimeOffset now);
    bool VerifyChallenge(Guid tenant, DownloadAllocationsRequest request, DateTimeOffset now);
}
