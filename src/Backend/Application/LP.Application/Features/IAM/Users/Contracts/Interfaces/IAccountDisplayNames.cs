namespace LP.Application.Features.IAM.Users.Contracts.Interfaces;

/// <summary>
/// Names other modules may show for actor ids they recorded. It needs no user-administration permission, so it returns names
/// only, and only for the current workspace.
/// </summary>
public interface IAccountDisplayNames
{
    /// <summary>
    /// Returns an entry for every requested id. Former accounts of the workspace keep their name; an id that is unknown or
    /// belongs to another workspace gets a neutral label, never the id.
    /// </summary>
    Task<IReadOnlyDictionary<string, string>> FindAsync(IEnumerable<string> actorIds, CancellationToken ct);
}
