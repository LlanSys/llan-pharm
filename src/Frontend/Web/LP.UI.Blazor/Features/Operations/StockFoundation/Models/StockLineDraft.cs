namespace LP.UI.Blazor.Features.Operations.StockFoundation.Models;
internal sealed class StockLineDraft
{
    public Guid BatchId { get; set; }
    public long Quantity { get; set; } = 1;
    public Guid? PackId { get; set; }
    public decimal BaseUnitCost { get; set; }
}
