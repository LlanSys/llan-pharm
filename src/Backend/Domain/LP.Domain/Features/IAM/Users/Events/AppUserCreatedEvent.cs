using LP.Domain.Features.IAM.Contracts;
using LP.Domain.Shared.Contracts;
using LP.Domain.Shared.Contracts.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace LP.Domain.Features.IAM.Users.Events;

public sealed record AppUserCreatedEvent(
    string UserId,
    Guid TenantId,
    string UserName,
    string FullName,
    string Email,
    DateTimeOffset OccurredAt) : IDomainEvent;
