using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockJournal.Dtos;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using MediatR;
namespace LP.Application.Features.Operations.StockJournal;

public sealed record GetOfflineStaffAssignmentsQuery(int Page = 0) : IRequest<AppResponse<PageResponse<OfflineStaffAssignmentResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Offline journal windows and staff authority gate till operation and must show current state.";
}
