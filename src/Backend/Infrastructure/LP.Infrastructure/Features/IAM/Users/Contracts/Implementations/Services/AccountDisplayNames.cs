using LP.Application.Features.IAM.Users.Contracts.Interfaces;
using LP.Domain.Features.IAM.Contracts;
using LP.Domain.Shared.Contracts.Common;
using Microsoft.EntityFrameworkCore;

namespace LP.Infrastructure.Features.IAM.Users.Contracts.Implementations.Services;

internal sealed class AccountDisplayNames(IIamUnitOfWork unit, ICurrentTenantProvider tenant) : IAccountDisplayNames
{
    private const string UnknownUser = "Unknown user";

    public async Task<IReadOnlyDictionary<string, string>> FindAsync(IEnumerable<string> actorIds, CancellationToken ct)
    {
        var names = actorIds.Distinct(StringComparer.Ordinal).ToDictionary(id => id,
            id => string.Equals(id, ICurrentActorProvider.SystemActor, StringComparison.Ordinal) ? ICurrentActorProvider.SystemActor : UnknownUser,
            StringComparer.Ordinal);

        var ids = names.Keys.Where(id => !string.Equals(id, ICurrentActorProvider.SystemActor, StringComparison.Ordinal)).ToArray();

        if (ids.Length == 0)
        {
            return names;
        }

        // Deleted accounts still name the work they did, so the filters are off and the workspace is matched explicitly.
        var owner = tenant.TenantId;
        var accounts = await unit.UserRepository.ListAsync(query => query.IgnoreQueryFilters()
            .Where(user => user.TenantId == owner && ids.Contains(user.Id))
            .Select(user => new { user.Id, user.FirstName, user.LastName }), ct).ConfigureAwait(false);

        foreach (var account in accounts)
        {
            var name = $"{account.FirstName} {account.LastName}".Trim();

            if (name.Length > 0)
            {
                names[account.Id] = name;
            }
        }

        return names;
    }
}
