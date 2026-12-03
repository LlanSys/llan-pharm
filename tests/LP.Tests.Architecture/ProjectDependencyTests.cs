using System.Xml.Linq;
using FluentAssertions;

namespace LP.Tests.Architecture;

public sealed class ProjectDependencyTests
{
    public static TheoryData<string, string[]> DirectProjectGraph => new()
    {
        { "Backend/Domain/LP.Domain", [] },
        { "Shared/LP.SharedKernel", [] },
        { "Shared/LP.SharedKernel.Validation", ["Backend/Domain/LP.Domain", "Shared/LP.SharedKernel"] },
        {
            "Backend/Application/LP.Application",
            ["Backend/Domain/LP.Domain", "Shared/LP.SharedKernel", "Shared/LP.SharedKernel.Validation"]
        },
        { "Backend/Persistence/LP.Persistence", ["Backend/Domain/LP.Domain"] },
        {
            "Backend/Infrastructure/LP.Infrastructure",
            ["Backend/Application/LP.Application", "Backend/Persistence/LP.Persistence"]
        },
        {
            "Backend/Api/LP.Api",
            ["Backend/Application/LP.Application", "Backend/Infrastructure/LP.Infrastructure",
                "Backend/Persistence/LP.Persistence"]
        },
        { "Frontend/Web/LP.UI.Blazor", ["Shared/LP.SharedKernel"] },
        { "Frontend/Web/LP.UI.Till", [] }
    };

    [Theory]
    [MemberData(nameof(DirectProjectGraph))]
    public void Project_Declares_Only_Its_Approved_Direct_References(string project, string[] approvedReferences)
    {
        var projectFile = GetProjectFile(project);
        var projectDirectory = Path.GetDirectoryName(projectFile)!;
        var references = XDocument.Load(projectFile)
            .Descendants()
            .Where(element => element.Name.LocalName == "ProjectReference")
            .Select(element => (string?)element.Attribute("Include"))
            .Where(include => include is not null)
            .SelectMany(include => include!.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Select(include => Path.GetFullPath(include.Replace('\\', '/'), projectDirectory))
            .ToArray();

        references.Should().BeEquivalentTo(
            approvedReferences.Select(GetProjectFile),
            because: "{0} has an explicit direct project dependency boundary", project);
    }

    private static string GetProjectFile(string project)
    {
        return Path.GetFullPath(Path.Combine(
            AssemblyReferences.RepoRoot, "src", project, Path.GetFileName(project) + ".csproj"));
    }
}
