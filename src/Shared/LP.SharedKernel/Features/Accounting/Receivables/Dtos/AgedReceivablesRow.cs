namespace LP.SharedKernel.Features.Accounting.Receivables.Dtos;

/// <summary>
/// One customer's open invoices by days past due and their unused credit (shown positive). Balance is the buckets less that
/// credit. Deposits are held as a liability and shown apart.
/// </summary>
public sealed record AgedReceivablesRow(Guid CustomerId, string Code, string Name, decimal Current, decimal Days1To30, decimal Days31To60,
    decimal Days61To90, decimal Over90, decimal UnusedCredit, decimal Balance, decimal Deposits);
