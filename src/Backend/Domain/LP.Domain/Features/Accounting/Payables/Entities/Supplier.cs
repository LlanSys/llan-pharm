using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Payables.Entities;

/// <summary>
/// A supplier account in one set of books. Its payables control account is fixed when it is created, so its subledger balance
/// always reconciles to one control account. Purchasing (M12) refers to suppliers by identifier.
/// </summary>
public sealed class Supplier : BaseEntity
{
    private Supplier()
    {
    }

    [SetsRequiredMembers]
    public Supplier(Guid bookId, string code, string name, string? kraPin, int paymentTermsDays, Guid? defaultExpenseAccountId,
        Guid payablesAccountId, string actor)
    {
        ArgumentNullException.ThrowIfNull(code);
        ArgumentNullException.ThrowIfNull(actor);
        BookId = bookId;
        Code = code.Trim().ToUpperInvariant();
        PayablesAccountId = payablesAccountId;
        CreatedBy = actor;
        Apply(name, kraPin, paymentTermsDays, defaultExpenseAccountId);
    }

    public Guid BookId { get; private set; }
    public string Code { get; private set; } = "";
    public string Name { get; private set; } = "";
    public string? KraPin { get; private set; }

    /// <summary>Days from the invoice date to the due date unless an invoice states its own due date.</summary>
    public int PaymentTermsDays { get; private set; }

    /// <summary>The account offered first on this supplier's invoice lines.</summary>
    public Guid? DefaultExpenseAccountId { get; private set; }

    public Guid PayablesAccountId { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void Update(string name, string? kraPin, int paymentTermsDays, Guid? defaultExpenseAccountId, bool isActive, string actor,
        DateTimeOffset now)
    {
        Apply(name, kraPin, paymentTermsDays, defaultExpenseAccountId);
        IsActive = isActive;
        SetUpdatedInfo(actor, now);
    }

    private void Apply(string name, string? kraPin, int paymentTermsDays, Guid? defaultExpenseAccountId)
    {
        ArgumentNullException.ThrowIfNull(name);
        Name = name.Trim();
        KraPin = string.IsNullOrWhiteSpace(kraPin) ? null : kraPin.Trim().ToUpperInvariant();
        PaymentTermsDays = paymentTermsDays;
        DefaultExpenseAccountId = defaultExpenseAccountId;
    }
}
