using System.ComponentModel.DataAnnotations;
namespace LP.Api.Configuration;

public sealed class TillHostingSettings
{
    public const string SectionName = "TillHosting";
    public bool Enabled
    {
        get; init;
    }
    [Required]
    public string PublishedPath { get; init; } = "wwwroot";
}
