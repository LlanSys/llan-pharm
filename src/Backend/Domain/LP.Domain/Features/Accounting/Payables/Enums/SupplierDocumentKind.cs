namespace LP.Domain.Features.Accounting.Payables.Enums;

/// <summary>An invoice raises what is owed to a supplier; a credit note lowers it and always points at the invoice it corrects.</summary>
public enum SupplierDocumentKind
{
    Invoice,
    CreditNote
}
