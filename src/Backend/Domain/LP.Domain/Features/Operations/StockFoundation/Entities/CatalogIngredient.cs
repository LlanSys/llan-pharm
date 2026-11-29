using System.Diagnostics.CodeAnalysis;

namespace LP.Domain.Features.Operations.StockFoundation.Entities;
public sealed class CatalogIngredient : CatalogRecord
{
    private CatalogIngredient()
    {
    }

    [SetsRequiredMembers]
    public CatalogIngredient(string code, string name, string actor)
    {
        ArgumentNullException.ThrowIfNull(code);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(actor);
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        CreatedBy = actor;
    }

    public string Code { get; private set; } = "";
    public string Name { get; private set; } = "";
}
