using System.Text.Json.Serialization;

namespace LP.SharedKernel.Features.Shared.Dashboard;

[JsonConverter(typeof(JsonStringEnumConverter<DashboardAttentionKind>))]
public enum DashboardAttentionKind
{
    PersonalAction,
    TeamAction,
    Information,
    AssignedAction
}
