using System.Text.Json.Serialization;

namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

/// <param name="ReasonCode">Required on adjustments: one of <see cref="StockAdjustmentReasonCodes"/>. Absent on other kinds.</param>
public sealed record CreateStockDocumentRequest(Guid OperationId, Guid LocationId, string Kind, string Reference, string Reason,
    IReadOnlyList<StockInputLine> Lines,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ReasonCode = null);
