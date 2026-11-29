using LP.Domain.Features.Operations.Branches.Entities;
using LP.Domain.Features.Operations.Contracts;
using LP.Domain.Features.Operations.Enrollment.Entities;
using LP.Domain.Shared.Contracts.Repositories;
using LP.Persistence.Common;
using LP.Persistence.Common.Repositories;
using LP.Persistence.Features.Operations.DataContext;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
namespace LP.Persistence.Features.Operations;

public sealed class OperationsUnitOfWork(OperationsDBContext db, IPublisher publisher,
    ILogger<OperationsUnitOfWork> logger, TimeProvider clock)
    : BaseUnitOfWork<OperationsDBContext>(db, publisher, logger, clock), IOperationsUnitOfWork
{
    public IRepository<PharmacyBranch> Branches { get; } = new Repository<PharmacyBranch>(db);
    public IRepository<TillRegistration> Tills { get; } = new Repository<TillRegistration>(db);
    public IRepository<EnrollmentAudit> Audit { get; } = new Repository<EnrollmentAudit>(db);

    public async Task LockTenantAsync(CancellationToken cancellationToken)
    {
        // One consistently ordered transaction-owned lock serializes this low-volume setup workflow.
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"LP:Operations:{db.CurrentTenantId:D}"));
        var key = BinaryPrimitives.ReadInt64LittleEndian(bytes);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({key})", cancellationToken).ConfigureAwait(false);
    }
}
