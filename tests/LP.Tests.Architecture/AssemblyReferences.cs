using System.Reflection;
using LP.Api.Common.Controllers;
using LP.Application.Features.Shared.OrgSettings.SaveCatalogSetting;
using LP.Domain.Shared.Entities;
using LP.Persistence.Features.Shared.DataContext;
using LP.SharedKernel.Features.Shared.Lookups.Dtos;
using LP.SharedKernel.Validation.Features.Shared.Lookups.Validators;
using LP.UI.Blazor.Components;
using InfrastructureRegistration = LP.Infrastructure.Extensions.DependencyInjection;

namespace LP.Tests.Architecture;

internal static class AssemblyReferences
{
    internal static readonly Assembly Domain = typeof(BaseEntity).Assembly;
    internal static readonly Assembly Api = typeof(BaseController).Assembly;
    internal static readonly Assembly Application = typeof(SaveCatalogOrgSettingCommand).Assembly;
    internal static readonly Assembly Infrastructure = typeof(InfrastructureRegistration).Assembly;
    internal static readonly Assembly Persistence = typeof(SharedDBContext).Assembly;
    internal static readonly Assembly SharedKernel = typeof(LookupResponse).Assembly;
    internal static readonly Assembly SharedKernelValidation = typeof(GetLookupRequestValidator).Assembly;
    internal static readonly Assembly Blazor = typeof(App).Assembly;

    internal static string RepoRoot => FindRepoRoot();

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "src")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new DirectoryNotFoundException("Could not locate repository root from architecture test output directory.");
    }
}
