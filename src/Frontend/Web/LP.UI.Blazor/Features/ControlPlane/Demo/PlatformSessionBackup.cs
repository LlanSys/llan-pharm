using LP.UI.Blazor.Features.IAM.Users.Models;

namespace LP.UI.Blazor.Features.ControlPlane.Demo;

public sealed record PlatformSessionBackup(
    string? AccessToken,
    string? RefreshToken,
    string? SessionId,
    WorkspaceSelectionInfo? Workspace = null);
