using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using LP.Domain.Features.Accounting.Contracts;
using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Shared.Contracts.Repositories;
using LP.Persistence.Common;
using LP.Persistence.Common.Repositories;
using LP.Persistence.Features.Accounting.DataContext;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LP.Persistence.Features.Accounting;

public sealed class AccountingUnitOfWork(AccountingDBContext db, IPublisher publisher,
    ILogger<AccountingUnitOfWork> logger, TimeProvider clock)
    : BaseUnitOfWork<AccountingDBContext>(db, publisher, logger, clock), IAccountingUnitOfWork
{
    public IRepository<AccountingBook> Books { get; } = new Repository<AccountingBook>(db);
    public IRepository<LedgerAccount> Accounts { get; } = new Repository<LedgerAccount>(db);
    public IRepository<FiscalYear> FiscalYears { get; } = new Repository<FiscalYear>(db);
    public IRepository<FiscalPeriod> Periods { get; } = new Repository<FiscalPeriod>(db);
    public IRepository<Journal> Journals { get; } = new Repository<Journal>(db);
    public IRepository<JournalLine> JournalLines { get; } = new Repository<JournalLine>(db);
    public IRepository<PostingRoleMapping> PostingRoles { get; } = new Repository<PostingRoleMapping>(db);

    public async Task LockBookAsync(Guid bookId, CancellationToken cancellationToken)
    {
        // A transaction-owned lock per tenant and book keeps journal numbers gapless and period changes serialized.
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"LP:Accounting:{db.CurrentTenantId:D}:{bookId:D}"));
        var key = BinaryPrimitives.ReadInt64LittleEndian(bytes);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({key})", cancellationToken).ConfigureAwait(false);
    }
}
