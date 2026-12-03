using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using MediatR;

namespace LP.Application.Features.Operations.StockFoundation;

public sealed record GetReorderProposalQuery(Guid LocationId, Guid ProductId, long Minimum, long Target) : IRequest<AppResponse<ReorderProposalResponse>>, ICachableRequest
{
    public string CacheGroup => "stock-foundation";
    public string Discriminator => "GetReorderProposal";
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
