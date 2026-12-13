using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Shared.Contracts;
using LP.Domain.Shared.Contracts.Repositories;

namespace LP.Domain.Features.Accounting.Contracts;

public interface IAccountingUnitOfWork : ITransactionalUnitOfWork
{
    IRepository<AccountingBook> Books
    {
        get;
    }

    IRepository<LedgerAccount> Accounts
    {
        get;
    }

    IRepository<FiscalYear> FiscalYears
    {
        get;
    }

    IRepository<FiscalPeriod> Periods
    {
        get;
    }

    IRepository<Journal> Journals
    {
        get;
    }

    IRepository<JournalLine> JournalLines
    {
        get;
    }

    IRepository<PostingRoleMapping> PostingRoles
    {
        get;
    }

    /// <summary>Serializes ledger writes of one book (journal numbering, period changes) inside the current transaction.</summary>
    Task LockBookAsync(Guid bookId, CancellationToken cancellationToken);
}
