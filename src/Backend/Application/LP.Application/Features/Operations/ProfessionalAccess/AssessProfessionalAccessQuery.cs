using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;
using LP.Domain.Features.Operations.ProfessionalAccess.Enums;
using LP.Application.Contracts.Interfaces.Common;
namespace LP.Application.Features.Operations.ProfessionalAccess;

public sealed record AssessProfessionalAccessQuery(Guid BranchId, ProfessionalAction Action, bool Offline = false) : IRequest<AppResponse<ProfessionalAccessDecision>>, ICachableRequest
{
    public string CacheGroup => "professional-access";
    public string Discriminator => GetType().Name;
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
