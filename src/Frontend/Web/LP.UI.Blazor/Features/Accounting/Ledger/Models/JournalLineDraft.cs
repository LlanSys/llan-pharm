namespace LP.UI.Blazor.Features.Accounting.Ledger.Models;

internal sealed class JournalLineDraft
{
    public Guid AccountId { get; set; }
    public Guid? BranchId { get; set; }
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public string? Narration { get; set; }
}
