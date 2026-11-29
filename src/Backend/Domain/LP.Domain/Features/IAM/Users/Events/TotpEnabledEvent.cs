using LP.Domain.Features.IAM.Contracts;
using LP.Domain.Shared.Contracts;
using LP.Domain.Shared.Contracts.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace LP.Domain.Features.IAM.Users.Events;

public sealed record TotpEnabledEvent(string UserId, DateTimeOffset OccurredAt) : IDomainEvent;
