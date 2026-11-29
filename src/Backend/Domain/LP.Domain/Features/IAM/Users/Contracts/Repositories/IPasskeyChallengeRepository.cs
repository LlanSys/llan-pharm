using LP.Domain.Features.IAM.Users.Entities;
using LP.Domain.Shared.Contracts.Repositories;

namespace LP.Domain.Features.IAM.Users.Contracts.Repositories;

public interface IPasskeyChallengeRepository : IRepository<PasskeyChallenge>
{
    Task ReplaceAsync(PasskeyChallenge challenge, CancellationToken cancellationToken);
    Task<string?> ConsumeAsync(string key, DateTime utcNow, CancellationToken cancellationToken);
}
