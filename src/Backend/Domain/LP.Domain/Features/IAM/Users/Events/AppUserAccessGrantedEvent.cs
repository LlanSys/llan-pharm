using LP.Domain.Shared.Contracts.Common;

namespace LP.Domain.Features.IAM.Users.Events;

public sealed record AppUserAccessGrantedEvent(string Id, Guid TenantId, string GrantedBy, DateTimeOffset OccurredAt) : IDomainEvent;
