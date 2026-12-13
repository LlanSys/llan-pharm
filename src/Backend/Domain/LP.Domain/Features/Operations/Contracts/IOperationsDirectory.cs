namespace LP.Domain.Features.Operations.Contracts;

/// <summary>
/// Read-only projection of legal owners and branches for other contexts. Operations remains the owner of both.
/// </summary>
public interface IOperationsDirectory
{
    Task<IReadOnlyList<LegalOwnerReference>> ListLegalOwnersAsync(CancellationToken ct);
    Task<LegalOwnerReference?> FindLegalOwnerAsync(Guid legalOwnerId, CancellationToken ct);
    Task<IReadOnlyList<BranchReference>> ListBranchesAsync(Guid legalOwnerId, CancellationToken ct);
}
