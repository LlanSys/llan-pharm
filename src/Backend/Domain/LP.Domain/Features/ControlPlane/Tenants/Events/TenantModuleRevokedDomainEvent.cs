using System;
using LP.Domain.Shared.Contracts.Common;

namespace LP.Domain.Features.ControlPlane.Tenants.Events;

public record TenantModuleRevokedDomainEvent(
    Guid TenantId,
    string ModuleKey,
    DateTimeOffset OccurredAt) : IDomainEvent;
