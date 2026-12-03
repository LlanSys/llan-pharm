using System.Diagnostics.CodeAnalysis;

namespace LP.Domain.Features.Operations.StockFoundation.Entities;
public sealed class StockLocation : CatalogRecord
{
    private StockLocation()
    {
    }

    [SetsRequiredMembers]
    public StockLocation(Guid branchId, Guid ownerId, string code, string name, string kind, string actor)
    {
        ArgumentNullException.ThrowIfNull(code);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(kind);
        ArgumentNullException.ThrowIfNull(actor);
        BranchId = branchId;
        LegalOwnerId = ownerId;
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Kind = kind;
        CreatedBy = actor;
    }

    public Guid BranchId { get; private set; }
    public Guid LegalOwnerId { get; private set; }
    public string Code { get; private set; } = "";
    public string Name { get; private set; } = "";
    public string Kind { get; private set; } = "";
}
