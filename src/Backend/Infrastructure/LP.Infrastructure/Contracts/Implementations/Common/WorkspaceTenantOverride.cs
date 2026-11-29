using LP.Domain.Shared.Contracts.Common;

namespace LP.Infrastructure.Contracts.Implementations.Common;
internal sealed class WorkspaceTenantOverride : IWorkspaceTenantOverride { public Guid? TenantId { get; set; } }
