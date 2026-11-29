using LP.Domain.Shared.Contracts.Common;
using LP.Domain.Shared.ValueObjects;

namespace LP.Domain.Features.Shared.Payments.Events;

public sealed record PaymentCancelledEvent(
    Guid PaymentRecordId,
    string CustomerReference,
    string Provider,
    Money Amount,
    string Reason,
    DateTimeOffset OccurredAt) : IDomainEvent;
