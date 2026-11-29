using System.Diagnostics.CodeAnalysis;

namespace LP.Domain.Features.Operations.StockFoundation.Entities;
public sealed class LegalOwner : CatalogRecord
{
    private LegalOwner()
    {
    }

    [SetsRequiredMembers]
    public LegalOwner(string code, string name, string registration, string actor)
    {
        ArgumentNullException.ThrowIfNull(code);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(registration);
        ArgumentNullException.ThrowIfNull(actor);
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        RegistrationReference = registration.Trim();
        CreatedBy = actor;
    }

    public string Code { get; private set; } = "";
    public string Name { get; private set; } = "";
    public string RegistrationReference { get; private set; } = "";
    public string Currency { get; private set; } = "KES";
}
