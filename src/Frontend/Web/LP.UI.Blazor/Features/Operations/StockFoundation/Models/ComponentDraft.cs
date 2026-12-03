namespace LP.UI.Blazor.Features.Operations.StockFoundation.Models;
internal sealed class ComponentDraft
{
    public Guid IngredientId { get; set; }
    public decimal Numerator { get; set; }
    public string NumeratorUnit { get; set; } = "";
    public decimal Denominator { get; set; }
    public string DenominatorUnit { get; set; } = "";
}
