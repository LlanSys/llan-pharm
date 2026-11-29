using System.Diagnostics.CodeAnalysis;

namespace LP.Domain.Features.Operations.StockFoundation.Entities;
public sealed class CatalogFormulation : CatalogRecord
{
    private CatalogFormulation()
    {
    }

    [SetsRequiredMembers]
    public CatalogFormulation(string name, string form, string route, string release, string source, string sourceVersion, string permittedUse, string actor)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(form);
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(release);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(sourceVersion);
        ArgumentNullException.ThrowIfNull(permittedUse);
        ArgumentNullException.ThrowIfNull(actor);
        Name = name.Trim();
        DosageForm = form.Trim();
        Route = route.Trim();
        Release = release.Trim();
        Source = source.Trim();
        SourceVersion = sourceVersion.Trim();
        PermittedUse = permittedUse.Trim();
        CreatedBy = actor;
    }

    public string Name { get; private set; } = "";
    public string DosageForm { get; private set; } = "";
    public string Route { get; private set; } = "";
    public string Release { get; private set; } = "";
    public string Source { get; private set; } = "";
    public string SourceVersion { get; private set; } = "";
    public string PermittedUse { get; private set; } = "";
    public string? VerifiedBy { get; private set; }
    public DateTimeOffset? VerifiedAt { get; private set; }
    public string? VerificationEvidence { get; private set; }
    public ICollection<FormulationComponent> Components { get; private set; } = [];

    public bool Verify(string actor, string evidence, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(actor) || string.IsNullOrWhiteSpace(evidence) || actor == CreatedBy || Components.Count == 0)
        {
            return false;
        }

        if (VerifiedAt.HasValue)
        {
            return VerificationEvidence == evidence.Trim();
        }

        VerifiedBy = actor;
        VerifiedAt = now;
        VerificationEvidence = evidence.Trim();
        return true;
    }
}
