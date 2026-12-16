using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using MediatR;

namespace LP.Application.Features.Accounting.Cash;

/// <summary>A CSV statement file with the period and balances printed on the statement. The file is checked against them.</summary>
public sealed record ImportBankStatementCommand(Guid CashAccountId, string FileName, DateOnly FromDate, DateOnly ToDate, decimal OpeningBalance,
    decimal ClosingBalance, long Length, Stream Content) : IRequest<AppResponse<Guid>>, INoCacheInvalidation
{
    public const int MaxFileBytes = 2 * 1024 * 1024;
    public const int MaxRequestBytes = MaxFileBytes + 16 * 1024;
}
