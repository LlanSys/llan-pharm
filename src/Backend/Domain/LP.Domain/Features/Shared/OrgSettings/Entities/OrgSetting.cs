using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Shared.OrgSettings.Entities;

public class OrgSetting : BaseEntity
{
    public required string Key { get; set; }
    public required string Value { get; set; }
    public string? Description { get; set; }

    // For EF Core
    protected OrgSetting() { }

    [SetsRequiredMembers]
    public OrgSetting(string key, string value, string createdBy, string? description = null)
    {
        Key = key;
        Value = value;
        Description = description;
        CreatedBy = createdBy;
    }
}
