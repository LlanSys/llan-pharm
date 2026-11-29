using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.IAM.Users.Entities;

public sealed class PasskeyChallenge : BaseEntity
{
    public required string Key { get; init; }
    public required string OptionsJson { get; init; }
    public DateTime ExpiresAtUtc { get; init; }
}
