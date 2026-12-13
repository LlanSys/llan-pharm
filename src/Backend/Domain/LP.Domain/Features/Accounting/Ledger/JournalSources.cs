namespace LP.Domain.Features.Accounting.Ledger;

/// <summary>Source kinds owned by the ledger itself. Other contexts supply their own kinds through the posting contract.</summary>
public static class JournalSources
{
    public const string Manual = "Manual";
    public const string Opening = "Opening";
    public const string Reversal = "Reversal";

    public static bool IsPreparedByPerson(string sourceKind)
    {
        return sourceKind is Manual or Opening;
    }
}
