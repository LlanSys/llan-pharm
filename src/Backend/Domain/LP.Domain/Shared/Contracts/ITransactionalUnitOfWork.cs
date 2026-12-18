using LP.Domain.Shared.Contracts.Common;
using LP.Domain.Features.IAM.Users.Contracts.Repositories;
using LP.Domain.Shared.Contracts.Repositories;

namespace LP.Domain.Shared.Contracts;

/// <summary>Common transactional operations and domain event management shared by all BC unit-of-work interfaces.</summary>
public interface ITransactionalUnitOfWork
{
    Task<TResult> ExecuteInTransactionAsync<TResult>(Func<Task<TResult>> operation, CancellationToken cancellationToken);
    Task<TResult> ExecuteInTransactionWithRetryAsync<TResult>(Func<Task<TResult>> operation, int maxRetries = 3, int baseDelayMs = 50, CancellationToken cancellationToken = default);
    Task<int> CompleteAsync(CancellationToken ct = default);
    IReadOnlyList<IDomainEvent> GetPendingDomainEvents();
    void ClearDomainEvents();
}
