using LP.Domain.Shared;
using LP.Domain.Shared.Contracts.Common;
using Microsoft.AspNetCore.Identity;

namespace LP.Domain.Features.IAM.Users.Entities;

public sealed class AppRole : IdentityRole, ISoftDeletable
{
    /// <summary>The module a template role belongs to, stored in the form <see cref="ModuleKeys.Normalize"/> gives.</summary>
    public string? ModuleKey { get; set => field = ModuleKeys.NormalizeOptional(value); }
    public string? TemplateKey { get; set; }
    public int TemplateVersion { get; set; }
    public Guid TenantId { get; set; }
    public bool IsDeleted { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public string? DeletedBy { get; set; }

    public void MarkAsDeleted(string deletedBy, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deletedBy);

        IsDeleted = true;
        DeletedAt = now;
        DeletedBy = deletedBy;
    }
}
