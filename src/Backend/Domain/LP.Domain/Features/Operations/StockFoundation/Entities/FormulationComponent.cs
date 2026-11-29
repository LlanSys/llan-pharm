using System.Diagnostics.CodeAnalysis;

namespace LP.Domain.Features.Operations.StockFoundation.Entities;
public sealed class FormulationComponent : CatalogRecord
{
    private FormulationComponent()
    {
    }

    [SetsRequiredMembers]
    public FormulationComponent(Guid formulationId, Guid ingredientId, decimal numerator, string numeratorUnit, decimal denominator, string denominatorUnit, string actor)
    {
        ArgumentNullException.ThrowIfNull(numeratorUnit);
        ArgumentNullException.ThrowIfNull(denominatorUnit);
        ArgumentNullException.ThrowIfNull(actor);
        FormulationId = formulationId;
        IngredientId = ingredientId;
        Numerator = numerator;
        NumeratorUnit = numeratorUnit;
        Denominator = denominator;
        DenominatorUnit = denominatorUnit;
        CreatedBy = actor;
    }

    public Guid FormulationId { get; private set; }
    public Guid IngredientId { get; private set; }
    public decimal Numerator { get; private set; }
    public string NumeratorUnit { get; private set; } = "";
    public decimal Denominator { get; private set; }
    public string DenominatorUnit { get; private set; } = "";
}
