using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockJournal.Dtos;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using MediatR;
namespace LP.Application.Features.Operations.StockJournal;

public sealed record GetOfflineStaffAssignmentsQuery(int Page = 0) : IRequest<AppResponse<PageResponse<OfflineStaffAssignmentResponse>>>, ICachableRequest
{
    public string CacheGroup => "stock-journal";
    public string Discriminator => GetType().Name;
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
