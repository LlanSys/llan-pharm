namespace LP.Domain.Features.Accounting.Receivables.Enums;

/// <summary>An invoice raises what a customer owes; a credit note lowers it and always points at the invoice it corrects.</summary>
public enum CustomerDocumentKind
{
    Invoice,
    CreditNote
}
