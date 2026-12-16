namespace LP.SharedKernel.Features.Accounting.Cash.Dtos;

public sealed record BankStatementResponse(Guid Id, string FileName, DateOnly FromDate, DateOnly ToDate, decimal OpeningBalance, decimal ClosingBalance,
    int LineCount, int DuplicateCount, int SkippedCount, bool IsVoided, string CreatedBy, string CreatedByName, DateTimeOffset CreatedAt);
