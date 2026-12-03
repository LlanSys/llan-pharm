using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;
using LP.Application.Contracts.Interfaces.Common;
namespace LP.Application.Features.Operations.ProfessionalAccess;

public sealed record GetProfessionalCredentialsQuery(int Page = 0, bool OnlyMine = false) : IRequest<AppResponse<PageResponse<ProfessionalCredentialResponse>>>, ICachableRequest
{
    public string CacheGroup => "professional-access";
    public string Discriminator => GetType().Name;
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
