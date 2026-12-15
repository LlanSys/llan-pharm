namespace LP.SharedKernel.Features.Accounting.Payables.Dtos;

/// <summary>
/// One supplier's open invoices by days past due, and its unused credit (advances and unallocated credit notes, shown positive).
/// Balance is the buckets less the credit.
/// </summary>
public sealed record AgedPayablesRow(Guid SupplierId, string Code, string Name, decimal Current, decimal Days1To30, decimal Days31To60,
    decimal Days61To90, decimal Over90, decimal UnallocatedCredit, decimal Balance);
