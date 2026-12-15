using LP.Domain.Features.Accounting.Payables.Enums;

namespace LP.Application.Features.Accounting.Payables;

internal static class PayablesValidation
{
    public static bool IsKindFilter(string? value)
    {
        return value is null || (Enum.TryParse<SupplierDocumentKind>(value, false, out var kind) && Enum.IsDefined(kind));
    }

    public static bool IsStatusFilter(string? value)
    {
        return value is null || (Enum.TryParse<PayablesStatus>(value, false, out var status) && Enum.IsDefined(status));
    }
}
