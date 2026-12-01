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
    public int Version { get; private set; } = 1;
    public DateTimeOffset? RetiredAt { get; private set; }
    public bool AllowsUndatedLots { get; private set; }
    public long? SealedContainerUnits { get; private set; }
    public long? SupplyPackUnits { get; private set; }
    public bool AllowsOpenedContainerReview { get; private set; }

    public long? SupplyIncrement()
    {
        return WholeContainerOnly && !SealedContainerUnits.HasValue
            ? null
            : SupplyPackUnits ?? SealedContainerUnits ?? 1;
    }

    public bool AcceptsPolicy(bool undated, long? container, long? pack)
    {
        return (!undated || Category != "Medicine") && WholeContainerOnly == container.HasValue
            && (container is null or >= 1 and <= 1_000_000_000) && (pack is null or >= 1 and <= 1_000_000_000)
            && (container is null || pack is null || pack % container == 0);
    }

    public bool TryPublish(int expectedVersion, string name, string source, string sourceVersion, string permittedUse,
        bool undated, long? container, long? pack, bool reviewOpened, string actor, DateTimeOffset now)
    {
        if (!CanAdvance(expectedVersion) || !AcceptsPolicy(undated, container, pack))
        {
            return false;
        }

        Name = name.Trim();
        Source = source.Trim();
        SourceVersion = sourceVersion.Trim();
        PermittedUse = permittedUse.Trim();
        AllowsUndatedLots = undated;
        SealedContainerUnits = container;
        SupplyPackUnits = pack;
        AllowsOpenedContainerReview = reviewOpened;
        Version++;
        SetUpdatedInfo(actor, now);
        return true;
    }

    public bool TryRetire(int expectedVersion, string actor, DateTimeOffset now)
    {
        if (!CanAdvance(expectedVersion))
        {
            return false;
        }

        Version++;
        RetiredAt = now;
        SetUpdatedInfo(actor, now);
        return true;
    }

    private bool CanAdvance(int expectedVersion)
    {
        return ApprovedAt.HasValue && !IsDeleted && !RetiredAt.HasValue && Version == expectedVersion && Version < int.MaxValue;
    }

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
