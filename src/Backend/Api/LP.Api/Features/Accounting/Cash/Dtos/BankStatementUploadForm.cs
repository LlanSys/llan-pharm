using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace LP.Api.Features.Accounting.Cash.Dtos;

public sealed class BankStatementUploadForm
{
    [Required] public IFormFile File { get; set; } = null!;
    public DateOnly FromDate
    {
        get; set;
    }
    public DateOnly ToDate
    {
        get; set;
    }
    public decimal OpeningBalance
    {
        get; set;
    }
    public decimal ClosingBalance
    {
        get; set;
    }
}
