using LP.Application.Contracts.Interfaces.Common;
using LP.Application.Utilities;
using LP.Domain.Features.IAM.Contracts;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.IAM.ReferenceData.Dtos;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LP.Application.Features.IAM.ReferenceData.Queries;


public sealed record GetIamReferenceDataQuery : IRequest<AppResponse<IamReferenceDataResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "IAM reference data is edited by administrators and re-read immediately by the editing screens.";
}
