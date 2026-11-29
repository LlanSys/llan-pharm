using LP.SharedKernel.Features.ControlPlane.Modules;

namespace LP.Application.Features.ControlPlane.Modules;
public static class ModulePageBindings
{
    public static bool IsImplemented(string path, string module) => DeployedModuleManifest.Pages.TryGetValue(path, out var owner) && string.Equals(owner, module, StringComparison.OrdinalIgnoreCase);
    public static string? Owner(string path) => DeployedModuleManifest.Pages.GetValueOrDefault(path);
}
