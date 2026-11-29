using LP.SharedKernel.Features.Shared.Reporting.Dtos;

namespace LP.Application.Features.Shared.Reporting.Contracts.Interfaces;

public interface IPdfReportService
{
    PdfReportResponse Generate(PdfReportRequest request);
}
