namespace LP.Domain.Features.Accounting.Cash;

/// <summary>The rows of a statement file, or the first reason it cannot be read. Skipped counts rows with no date, no amount or another status.</summary>
public sealed record StatementFileResult(IReadOnlyList<StatementFileRow> Rows, int Skipped, string? Error)
{
    public static StatementFileResult Refused(string error)
    {
        return new StatementFileResult([], 0, error);
    }
}
