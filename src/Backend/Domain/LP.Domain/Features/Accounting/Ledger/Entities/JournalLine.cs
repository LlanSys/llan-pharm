using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Ledger.Entities;

public sealed class JournalLine : BaseEntity
{
    private JournalLine()
    {
    }

    [SetsRequiredMembers]
    public JournalLine(Guid journalId, int lineNumber, Guid accountId, Guid? branchId, decimal debit, decimal credit,
        string? narration, string actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        JournalId = journalId;
        LineNumber = lineNumber;
        AccountId = accountId;
        BranchId = branchId;
        Debit = debit;
        Credit = credit;
        Narration = string.IsNullOrWhiteSpace(narration) ? null : narration.Trim();
        CreatedBy = actor;
    }

    public Guid JournalId { get; private set; }
    public int LineNumber { get; private set; }
    public Guid AccountId { get; private set; }
    public Guid? BranchId { get; private set; }
    public decimal Debit { get; private set; }
    public decimal Credit { get; private set; }
    public string? Narration { get; private set; }

    /// <summary>A line carries exactly one positive side.</summary>
    public bool IsOneSided => LedgerAmounts.IsValid(Debit) && LedgerAmounts.IsValid(Credit)
        && ((Debit > 0 && Credit == 0) || (Credit > 0 && Debit == 0));
}
