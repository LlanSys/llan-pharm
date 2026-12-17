using LP.SharedKernel.Features.Accounting.Ledger.Dtos;

namespace LP.Application.Features.Accounting.Ledger;

/// <summary>Collects the close checklist and decides whether a close may go ahead.</summary>
public sealed class CloseChecks
{
    private readonly List<CloseCheckResponse> _items = [];

    public IReadOnlyList<CloseCheckResponse> Items => _items;

    public IReadOnlyList<CloseCheckResponse> Failed => _items.Where(item => item.Status == CloseCheckStatuses.Failed).ToArray();

    public bool IsReady => Failed.Count == 0;

    public bool CanOverride => Failed.All(item => item.CanOverride);

    /// <summary>The problem is null when the check passes.</summary>
    public void Require(string title, string? problem, string passed, bool canOverride = true)
    {
        _items.Add(new CloseCheckResponse(title, problem is null ? CloseCheckStatuses.Passed : CloseCheckStatuses.Failed, problem ?? passed,
            canOverride));
    }

    /// <summary>Adds a note only when there is something to say. It never stops the close.</summary>
    public void Advise(string title, string? note)
    {
        if (note is not null)
        {
            _items.Add(new CloseCheckResponse(title, CloseCheckStatuses.Advice, note, true));
        }
    }

    /// <summary>Why the close must stop, or null when every check passes or a reason overrides the ones that may be overridden.</summary>
    public string? Refusal(string what, string? overrideReason)
    {
        var failed = Failed;

        if (failed.Count == 0 || (CanOverride && !string.IsNullOrWhiteSpace(overrideReason)))
        {
            return null;
        }

        var blocking = CanOverride ? failed : failed.Where(item => !item.CanOverride);
        return $"{what} cannot close yet. {string.Join(" ", blocking.Select(item => item.Detail))}";
    }
}
