using System.Diagnostics.CodeAnalysis;
using LP.Domain.Features.Accounting.Receivables.Enums;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Receivables.Entities;

/// <summary>
/// A customer account in one set of books: a credit customer or a scheme. Walk-in cash customers have none. The kind and the
/// receivables control account are fixed when it is created, so its subledger always reconciles to one control account.
/// </summary>
public sealed class Customer : BaseEntity
{
    private Customer()
    {
    }

    [SetsRequiredMembers]
    public Customer(Guid bookId, string code, CustomerKind kind, string name, string? kraPin, int paymentTermsDays, decimal? creditLimit,
        Guid receivablesAccountId, string actor)
    {
        ArgumentNullException.ThrowIfNull(code);
        ArgumentNullException.ThrowIfNull(actor);
        BookId = bookId;
        Code = code.Trim().ToUpperInvariant();
        Kind = kind;
        ReceivablesAccountId = receivablesAccountId;
        CreatedBy = actor;
        Apply(name, kraPin, paymentTermsDays, creditLimit);
    }

    public Guid BookId
    {
        get; private set;
    }
    public string Code { get; private set; } = "";
    public CustomerKind Kind
    {
        get; private set;
    }
    public string Name { get; private set; } = "";
    public string? KraPin
    {
        get; private set;
    }

    /// <summary>Days from the invoice date to the due date unless the sale states its own due date.</summary>
    public int PaymentTermsDays
    {
        get; private set;
    }

    /// <summary>The most this customer may owe at one time. Empty means no limit has been agreed and none is enforced.</summary>
    public decimal? CreditLimit
    {
        get; private set;
    }

    public Guid ReceivablesAccountId
    {
        get; private set;
    }

    /// <summary>An inactive customer takes no new credit. Open invoices can still be paid.</summary>
    public bool IsActive { get; private set; } = true;

    public void Update(string name, string? kraPin, int paymentTermsDays, decimal? creditLimit, bool isActive, string actor, DateTimeOffset now)
    {
        Apply(name, kraPin, paymentTermsDays, creditLimit);
        IsActive = isActive;
        SetUpdatedInfo(actor, now);
    }

    /// <summary>Why this customer cannot take on an amount of new credit, or null when they can.</summary>
    public string? CreditError(decimal balance, decimal amount)
    {
        if (!IsActive)
        {
            return $"Customer {Code} is inactive and takes no new credit.";
        }

        return CreditLimit is { } limit && balance + amount > limit
            ? $"Customer {Code} has {Math.Max(0m, limit - balance):0.00} of credit left; {amount:0.00} would pass the limit."
            : null;
    }

    private void Apply(string name, string? kraPin, int paymentTermsDays, decimal? creditLimit)
    {
        ArgumentNullException.ThrowIfNull(name);
        Name = name.Trim();
        KraPin = string.IsNullOrWhiteSpace(kraPin) ? null : kraPin.Trim().ToUpperInvariant();
        PaymentTermsDays = paymentTermsDays;
        CreditLimit = creditLimit;
    }
}
