using System.Diagnostics.CodeAnalysis;

namespace LP.Domain.Features.Operations.StockFoundation.Entities;
public sealed class CatalogProduct : CatalogRecord
{
    private CatalogProduct()
    {
    }

    [SetsRequiredMembers]
    public CatalogProduct(string sku, string name, string category, string baseUnit, Guid? formulationId, string manufacturer, string registration, bool wholeContainerOnly, string source, string sourceVersion, string permittedUse, string actor)
    {
        ArgumentNullException.ThrowIfNull(sku);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(category);
        ArgumentNullException.ThrowIfNull(baseUnit);
        ArgumentNullException.ThrowIfNull(manufacturer);
        ArgumentNullException.ThrowIfNull(registration);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(sourceVersion);
        ArgumentNullException.ThrowIfNull(permittedUse);
        ArgumentNullException.ThrowIfNull(actor);
        Sku = sku.Trim().ToUpperInvariant();
        Name = name.Trim();
        Category = category;
        BaseUnit = baseUnit.Trim().ToLowerInvariant();
        FormulationId = formulationId;
        Manufacturer = manufacturer.Trim();
        RegistrationReference = registration.Trim();
        WholeContainerOnly = wholeContainerOnly;
        Source = source.Trim();
        SourceVersion = sourceVersion.Trim();
        PermittedUse = permittedUse.Trim();
        CreatedBy = actor;
    }

    public string Sku { get; private set; } = "";
    public string Name { get; private set; } = "";
    public string Category { get; private set; } = "";
    public string BaseUnit { get; private set; } = "";
    public Guid? FormulationId { get; private set; }
    public string Manufacturer { get; private set; } = "";
    public string RegistrationReference { get; private set; } = "";
    public bool WholeContainerOnly { get; private set; }
    public string Source { get; private set; } = "";
    public string SourceVersion { get; private set; } = "";
    public string PermittedUse { get; private set; } = "";
    public string? ApprovedBy { get; private set; }
    public DateTimeOffset? ApprovedAt { get; private set; }
    public string? ApprovalEvidence { get; private set; }

    public bool Approve(string actor, string evidence, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(actor) || string.IsNullOrWhiteSpace(evidence) || actor == CreatedBy)
        {
            return false;
        }

        if (ApprovedAt.HasValue)
        {
            return ApprovalEvidence == evidence.Trim();
        }

        ApprovedBy = actor;
        ApprovedAt = now;
        ApprovalEvidence = evidence.Trim();
        return true;
    }
}
