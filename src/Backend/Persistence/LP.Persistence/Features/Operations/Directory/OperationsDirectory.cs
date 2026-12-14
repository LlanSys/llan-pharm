using LP.Domain.Features.Operations.Contracts;
using LP.Persistence.Features.Operations.DataContext;
using Microsoft.EntityFrameworkCore;

namespace LP.Persistence.Features.Operations.Directory;

internal sealed class OperationsDirectory(OperationsDBContext db) : IOperationsDirectory
{
    public async Task<IReadOnlyList<LegalOwnerReference>> ListLegalOwnersAsync(CancellationToken ct)
    {
        return await db.LegalOwners.AsNoTracking()
            .OrderBy(owner => owner.Code)
            .Select(owner => new LegalOwnerReference(owner.Id, owner.Code, owner.Name, owner.Currency))
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    public async Task<LegalOwnerReference?> FindLegalOwnerAsync(Guid legalOwnerId, CancellationToken ct)
    {
        return await db.LegalOwners.AsNoTracking()
            .Where(owner => owner.Id == legalOwnerId)
            .Select(owner => new LegalOwnerReference(owner.Id, owner.Code, owner.Name, owner.Currency))
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<BranchReference>> ListBranchesAsync(Guid legalOwnerId, CancellationToken ct)
    {
        return await db.Branches.AsNoTracking()
            .Where(branch => branch.LegalOwnerId == legalOwnerId)
            .OrderBy(branch => branch.Code)
            .Select(branch => new BranchReference(branch.Id, branch.Code, branch.Name, legalOwnerId, branch.IsActive))
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ProductReference>> ListProductsAsync(CancellationToken ct)
    {
        return await db.CatalogProducts.AsNoTracking()
            .Where(product => product.ApprovedAt != null)
            .OrderBy(product => product.Sku)
            .Select(product => new ProductReference(product.Id, product.Sku, product.Name, product.Category, product.RetiredAt == null))
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }
}
