using System.Diagnostics.CodeAnalysis;
using LP.Domain.Features.Accounting.Tax.Enums;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Tax.Entities;

/// <summary>
/// A tax code of one set of books. Its rates are effective-dated rows that are never edited; the KRA eTIMS tax type is
/// stored for the later fiscal integration and stays unconfirmed until the tax owner confirms it.
/// </summary>
public sealed class TaxCode : BaseEntity
{
    private TaxCode()
    {
    }

    [SetsRequiredMembers]
    public TaxCode(Guid bookId, string code, string name, TaxTreatment treatment, bool inputRecoverable, string? kraTaxType, string actor)
    {
        ArgumentNullException.ThrowIfNull(code);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(actor);
        BookId = bookId;
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Treatment = treatment;
        InputRecoverable = inputRecoverable;
        KraTaxType = Normalize(kraTaxType);
        CreatedBy = actor;
    }

    public Guid BookId { get; private set; }
    public string Code { get; private set; } = "";
    public string Name { get; private set; } = "";
    public TaxTreatment Treatment { get; private set; }

    /// <summary>Whether input VAT under this code may be claimed. It is copied onto each line when the line posts.</summary>
    public bool InputRecoverable { get; private set; }

    public bool IsActive { get; private set; } = true;

    /// <summary>The eTIMS tax type the code maps to. Not used for submission until the mapping is confirmed.</summary>
    public string? KraTaxType { get; private set; }

    public string? KraConfirmedBy { get; private set; }
    public DateTimeOffset? KraConfirmedAt { get; private set; }
    public bool IsKraConfirmed => KraConfirmedAt.HasValue;

    /// <summary>A rate must fit the treatment: zero for zero-rated, exempt and out-of-scope codes, positive for standard ones.</summary>
    public bool AcceptsRate(decimal ratePercent)
    {
        return Treatment == TaxTreatment.Standard ? ratePercent is > 0 and <= 100 : ratePercent == 0;
    }

    public void Update(string name, bool inputRecoverable, bool isActive, string? kraTaxType, string actor, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(name);
        var kra = Normalize(kraTaxType);

        if (!string.Equals(kra, KraTaxType, StringComparison.Ordinal))
        {
            // A changed mapping needs the tax owner to confirm it again.
            KraConfirmedAt = null;
            KraConfirmedBy = null;
        }

        Name = name.Trim();
        InputRecoverable = inputRecoverable;
        IsActive = isActive;
        KraTaxType = kra;
        SetUpdatedInfo(actor, now);
    }

    public bool ConfirmKraMapping(string actor, DateTimeOffset now)
    {
        if (KraTaxType is null || string.IsNullOrWhiteSpace(actor))
        {
            return false;
        }

        KraConfirmedBy = actor;
        KraConfirmedAt = now;
        SetUpdatedInfo(actor, now);
        return true;
    }

    private static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();
    }
}
