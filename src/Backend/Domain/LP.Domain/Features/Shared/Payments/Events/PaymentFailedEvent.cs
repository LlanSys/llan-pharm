using LP.Domain.Shared.Contracts.Common;
using LP.Domain.Shared.ValueObjects;
using MediatR;

namespace LP.Domain.Features.Shared.Payments.Events;

public sealed record PaymentFailedEvent(
    Guid PaymentRecordId,
    string CustomerReference,
    string Provider,
    Money Amount,
    string FailureReason,
    DateTimeOffset OccurredAt) : IDomainEvent;
