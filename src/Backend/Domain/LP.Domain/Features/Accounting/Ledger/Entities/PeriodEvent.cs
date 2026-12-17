using System.Diagnostics.CodeAnalysis;
using LP.Domain.Features.Accounting.Ledger.Enums;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Ledger.Entities;

/// <summary>
/// One close or reopen of a period, kept for the audit trail and never changed. A close that went ahead despite failed checks
/// keeps those checks and the reason given.
/// </summary>
public sealed class PeriodEvent : BaseEntity
{
    public const int ReasonLength = 240;

    private PeriodEvent()
    {
    }

    [SetsRequiredMembers]
    public PeriodEvent(Guid bookId, Guid periodId, PeriodEventKind kind, string? reason, IReadOnlyCollection<string> exceptions,
        DateTimeOffset occurredAt, string actor)
    {
        ArgumentNullException.ThrowIfNull(exceptions);
        ArgumentNullException.ThrowIfNull(actor);

        if (string.IsNullOrWhiteSpace(reason) && (exceptions.Count > 0 || kind == PeriodEventKind.Reopened))
        {
            throw new ArgumentException("Reopening a period, or closing it despite failed checks, needs a reason.", nameof(reason));
        }

        BookId = bookId;
        PeriodId = periodId;
        Kind = kind;
        Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        Exceptions = exceptions.Count == 0 ? null : string.Join('\n', exceptions);
        OccurredAt = occurredAt;
        CreatedBy = actor;
    }

    public Guid BookId { get; private set; }
    public Guid PeriodId { get; private set; }
    public PeriodEventKind Kind { get; private set; }
    public string? Reason { get; private set; }

    /// <summary>The failed checks that were overridden, one per line.</summary>
    public string? Exceptions { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }
}
