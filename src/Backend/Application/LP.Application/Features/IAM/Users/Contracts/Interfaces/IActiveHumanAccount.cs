namespace LP.Application.Features.IAM.Users.Contracts.Interfaces;

public interface IActiveHumanAccount
{
    Task<bool> IsEligibleAsync(string actorId, CancellationToken ct);
}
