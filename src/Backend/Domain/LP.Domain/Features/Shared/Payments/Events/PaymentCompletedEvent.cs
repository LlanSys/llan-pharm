using LP.Domain.Shared.Contracts.Common;
using LP.Domain.Shared.ValueObjects;
using MediatR;

namespace LP.Domain.Features.Shared.Payments.Events;

public sealed record PaymentCompletedEvent(
    Guid PaymentRecordId,
    string CustomerReference,
    string Provider,
    Money Amount,
    DateTimeOffset OccurredAt) : IDomainEvent;
