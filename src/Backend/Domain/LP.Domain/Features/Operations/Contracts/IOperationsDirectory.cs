namespace LP.Domain.Features.Operations.Contracts;

/// <summary>
/// Read-only projection of legal owners, branches and approved catalog products for other contexts. Operations remains their owner.
/// </summary>
public interface IOperationsDirectory
{
    Task<IReadOnlyList<LegalOwnerReference>> ListLegalOwnersAsync(CancellationToken ct);
    Task<LegalOwnerReference?> FindLegalOwnerAsync(Guid legalOwnerId, CancellationToken ct);
    Task<IReadOnlyList<BranchReference>> ListBranchesAsync(Guid legalOwnerId, CancellationToken ct);
    Task<IReadOnlyList<ProductReference>> ListProductsAsync(CancellationToken ct);
}
