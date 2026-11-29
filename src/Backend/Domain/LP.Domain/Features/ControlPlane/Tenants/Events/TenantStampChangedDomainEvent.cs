using System;
using LP.Domain.Shared.Contracts.Common;

namespace LP.Domain.Features.ControlPlane.Tenants.Events;

public record TenantStampChangedDomainEvent(
    Guid TenantId,
    Guid? OldStampId,
    Guid NewStampId,
    DateTimeOffset OccurredAt) : IDomainEvent;
