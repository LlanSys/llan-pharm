using LP.Application.Contracts.Interfaces.Common;
using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.IAM.Users.Dtos;
using LP.SharedKernel.Features.ControlPlane.Modules.Dtos;
namespace LP.Application.Features.ControlPlane.Modules;
public sealed record ApplyRoleTemplateCommand(ApplyRoleTemplateRequest Request) : IRequest<AppResponse<AdminRoleListResponse>>, INoCacheInvalidation;
