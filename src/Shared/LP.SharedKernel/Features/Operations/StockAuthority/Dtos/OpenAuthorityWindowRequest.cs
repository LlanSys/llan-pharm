using System.Text.Json.Serialization;
namespace LP.SharedKernel.Features.Operations.StockAuthority.Dtos;

public sealed record OpenAuthorityWindowRequest(Guid OperationId, Guid DeviceId, string Reference, int DurationMinutes, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool Consumable = false);
