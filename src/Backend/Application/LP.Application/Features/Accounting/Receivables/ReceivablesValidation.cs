using LP.Domain.Features.Accounting.Receivables.Enums;

namespace LP.Application.Features.Accounting.Receivables;

internal static class ReceivablesValidation
{
    public static bool IsCustomerKind(string? value)
    {
        return Enum.TryParse<CustomerKind>(value, false, out var kind) && Enum.IsDefined(kind);
    }

    public static bool IsReceiptKind(string? value)
    {
        return Enum.TryParse<CustomerReceiptKind>(value, false, out var kind) && Enum.IsDefined(kind);
    }

    public static bool IsDocumentFilter(string? value)
    {
        return value is null || (Enum.TryParse<CustomerDocumentKind>(value, false, out var kind) && Enum.IsDefined(kind));
    }

    public static bool IsStatusFilter(string? value)
    {
        return value is null || (Enum.TryParse<ReceivablesStatus>(value, false, out var status) && Enum.IsDefined(status));
    }
}
